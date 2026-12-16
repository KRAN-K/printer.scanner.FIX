using System.Diagnostics;
using System.Printing;
using System.ServiceProcess;
using System.Windows;

namespace PrinterFix;

public partial class MainWindow : Window
{
    private const string BrotherSupportUrl = "https://support.brother.com/g/b/downloadlist.aspx?c=us&lang=en&os=135&prod=hll3210cw_us_eu_as";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshPrinters();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshPrinters();

    private void RefreshPrinters()
    {
        try
        {
            using var server = new LocalPrintServer();
            var devices = server.GetPrintQueues(new[]
                { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections })
                .Select(q =>
                {
                    try
                    {
                        q.Refresh();
                        var status = q.QueueStatus.ToString();
                        var jobs = q.NumberOfJobs;
                        return new PrinterItem(q.Name,
                            string.IsNullOrWhiteSpace(status) ? "Ready" : status, jobs);
                    }
                    catch (Exception ex) { return new PrinterItem(q.Name, $"Unavailable: {ex.Message}", 0); }
                }).OrderBy(p => p.Name).ToList();

            PrintersList.ItemsSource = devices;
            StatusText.Text = devices.Count == 0
                ? "No installed printers found. Connect your printer, then refresh."
                : $"Found {devices.Count} installed printer(s). Select one to inspect or clear its queued jobs.";
        }
        catch (Exception ex) { StatusText.Text = $"Could not enumerate printers: {ex.Message}"; }
    }

    private void DiagnosePrinter_Click(object sender, RoutedEventArgs e)
    {
        if (PrintersList.SelectedItem is not PrinterItem selected)
        {
            StatusText.Text = "Select a printer first.";
            return;
        }

        try
        {
            using var server = new LocalPrintServer();
            var queue = server.GetPrintQueue(selected.Name);
            queue.Refresh();
            var flags = queue.QueueStatus;
            var advice = new List<string>();

            if (flags.HasFlag(PrintQueueStatus.PaperOut)) advice.Add("Load paper in the printer.");
            if (flags.HasFlag(PrintQueueStatus.PaperJam)) advice.Add("Clear the paper jam, then retry.");
            if (flags.HasFlag(PrintQueueStatus.PaperProblem)) advice.Add("Check paper size, tray and feed settings.");
            if (flags.HasFlag(PrintQueueStatus.TonerLow)) advice.Add("Toner is low; prepare a replacement cartridge.");
            if (flags.HasFlag(PrintQueueStatus.NoToner)) advice.Add("The printer reports no toner. Check or replace the toner cartridge.");
            if (flags.HasFlag(PrintQueueStatus.DoorOpen)) advice.Add("Close the printer access door or cover.");
            if (flags.HasFlag(PrintQueueStatus.OutputBinFull)) advice.Add("Empty the output tray.");
            if (flags.HasFlag(PrintQueueStatus.Offline)) advice.Add("Printer is offline. Check power, Wi-Fi/USB and Windows printer status.");
            if (flags.HasFlag(PrintQueueStatus.Error)) advice.Add("Windows reports a printer error. Check the device display and connection.");
            if (flags.HasFlag(PrintQueueStatus.Toner לow)) advice.Add("Toner is low; prepare a replacement cartridge.");
            if (flags.HasFlag(PrintQueueStatus.Paused)) advice.Add("The queue is paused. Resume it in Windows printer settings.");
            if (flags.HasFlag(PrintQueueStatus.Busy)) advice.Add("Printer is busy. Wait for the current job to finish.");
            if (flags.HasFlag(PrintQueueStatus.None) || advice.Count == 0) advice.Add("Windows reports no common queue fault. Check the printer display and connection if printing still fails.");

            var summary = $"Printer: {selected.Name}\\nQueue status: {flags}\\nPending jobs: {queue.NumberOfJobs}\\n\\nRecommended checks:\\n• "
                + string.Join("\\n• ", advice);
            MessageBox.Show(summary, "Printer diagnosis", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = $"Diagnosis complete for '{selected.Name}'.";
        }
        catch (Exception ex) { StatusText.Text = $"Could not diagnose printer: {ex.Message}"; }
    }

    private void BrotherButton_Click(object sender, RoutedEventArgs e) => OpenUrl(BrotherSupportUrl);

    private void OpenPrinterSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings:printers");

    private void OpenScannerSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings:printers");

    private void CheckSpooler_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var controller = new ServiceController("Spooler");
            controller.Refresh();
            StatusText.Text = $"Print Spooler: {controller.Status}.";
        }
        catch (Exception ex) { StatusText.Text = $"Unable to inspect Print Spooler: {ex.Message}"; }
    }

    private void RestartSpooler_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            "Restarting Print Spooler temporarily interrupts printing for every printer on this PC. Continue?",
            "Confirm spooler restart", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        try
        {
            using var controller = new ServiceController("Spooler");
            controller.Refresh();
            if (controller.Status != ServiceControllerStatus.Stopped)
                controller.Stop();
            controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
            controller.Start();
            controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
            StatusText.Text = "Print Spooler restarted successfully.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not restart Print Spooler. Try running PrinterFix as administrator. Details: {ex.Message}";
        }
    }

    private void ClearQueue_Click(object sender, RoutedEventArgs e)
    {
        if (PrintersList.SelectedItem is not PrinterItem selected)
        {
            StatusText.Text = "Select a printer first.";
            return;
        }

        var answer = MessageBox.Show(
            $"Cancel all pending print jobs for '{selected.Name}'? This cannot be undone.",
            "Confirm queue cleanup", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        try
        {
            using var server = new LocalPrintServer();
            var queue = server.GetPrintQueue(selected.Name);
            queue.Refresh();
            var jobs = queue.GetPrintJobInfoCollection().ToList();
            foreach (var job in jobs) job.Cancel();
            queue.Commit();
            StatusText.Text = $"Sent cancel requests for {jobs.Count} job(s) in '{selected.Name}'.";
            RefreshPrinters();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not clear the queue. Try running PrinterFix as administrator. Details: {ex.Message}";
        }
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private static void StartProcess(string file, string arguments) =>
        Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true });

    private sealed record PrinterItem(string Name, string Status, int Jobs);
}