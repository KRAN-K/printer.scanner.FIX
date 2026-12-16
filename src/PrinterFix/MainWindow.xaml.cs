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
            var server = new LocalPrintServer();
            var queues = server.GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections });
            var devices = queues.Select(q =>
            {
                string status;
                try { status = q.QueueStatus.ToString(); }
                catch { status = "Status unavailable"; }
                return new PrinterItem(q.Name, string.IsNullOrWhiteSpace(status) ? "Ready" : status);
            }).OrderBy(p => p.Name).ToList();

            PrintersList.ItemsSource = devices;
            StatusText.Text = devices.Count == 0
                ? "No installed printers found. Connect your printer, then refresh."
                : $"Found {devices.Count} installed printer(s). Select Windows settings for more options.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not enumerate printers: {ex.Message}";
        }
    }

    private void BrotherButton_Click(object sender, RoutedEventArgs e) => OpenUrl(BrotherSupportUrl);

    private void OpenPrinterSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings:printers");

    private void OpenScannerSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings: Printers");

    private void CheckSpooler_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var controller = new ServiceController("Spooler");
            controller.Refresh();
            StatusText.Text = $"Print Spooler: {controller.Status}.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Unable to inspect Print Spooler: {ex.Message}";
        }
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private static void StartProcess(string file, string arguments) =>
        Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true });

    private sealed record PrinterItem(string Name, string Status);
}