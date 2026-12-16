using System.Printing;
using System.Windows;

namespace PrinterFix;

public partial class MainWindow
{
    private void VerifyBrotherInstallation_Click(object sender, RoutedEventArgs e)
    {
        const string model = "HL-L3210CW";
        var matches = new List<string>();
        var inventory = new List<PrinterItem>();
        var matchedQueueNames = new List<string>();

        try
        {
            using var server = new LocalPrintServer();
            var queues = server.GetPrintQueues(new[]
            {
                EnumeratedPrintQueueTypes.Local,
                EnumeratedPrintQueueTypes.Connections
            });

            foreach (var queue in queues)
            {
                try
                {
                    queue.Refresh();
                    var queueStatus = queue.QueueStatus.ToString();
                    var item = new PrinterItem(
                        queue.Name,
                        string.IsNullOrWhiteSpace(queueStatus) ? "Ready" : queueStatus,
                        queue.NumberOfJobs);
                    inventory.Add(item);

                    PrinterDriverInfo? driver = null;
                    string? driverLookupWarning = null;
                    try
                    {
                        driver = PrinterDriverDiscovery.FindPrinter(queue.Name);
                    }
                    catch (Exception ex)
                    {
                        driverLookupWarning = ex.Message;
                    }

                    var modelEvidence =
                        queue.Name.Contains(model, StringComparison.OrdinalIgnoreCase) ||
                        (driver?.DriverName.Contains(model, StringComparison.OrdinalIgnoreCase) ?? false);

                    if (!modelEvidence) continue;

                    matchedQueueNames.Add(queue.Name);
                    matches.Add(
                        $"Queue: {queue.Name}\n" +
                        $"Windows queue status: {queue.QueueStatus}\n" +
                        $"Pending jobs: {queue.NumberOfJobs}\n" +
                        $"Driver: {driver?.DriverName ?? "Not reported"}\n" +
                        $"Port: {driver?.PortName ?? "Not reported"}\n" +
                        $"Network queue: {(driver is null ? "Not confirmed" : driver.IsNetworkPrinter ? "Yes" : "No")}\n" +
                        $"Shared: {(driver is null ? "Not confirmed" : driver.IsShared ? "Yes" : "No")}" +
                        (driverLookupWarning is null ? string.Empty : $"\nDriver inventory note: {driverLookupWarning}"));
                }
                catch (Exception ex)
                {
                    matches.Add($"A Windows printer queue could not be fully inspected: {ex.Message}");
                }
            }

            var displayedInventory = inventory.OrderBy(p => p.Name).ToList();
            PrintersList.ItemsSource = displayedInventory;
            var firstMatch = displayedInventory.FirstOrDefault(item => matchedQueueNames.Contains(item.Name, StringComparer.OrdinalIgnoreCase));
            if (firstMatch is not null) PrintersList.SelectedItem = firstMatch;

            if (matches.Count == 0)
            {
                MessageBox.Show(
                    "Windows did not expose an installed printer queue whose queue name or driver name identifies the Brother HL-L3210CW.\n\n" +
                    "This does not prove the printer is disconnected or faulty. Refresh devices, check Windows Settings > Bluetooth & devices > Printers & scanners, " +
                    "and confirm the Brother installer completed. If the queue has a custom name, use Diagnose selected printer to inspect it manually.",
                    "Brother installation verification",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                StatusText.Text = "No queue explicitly identified as Brother HL-L3210CW. No settings were changed.";
                return;
            }

            MessageBox.Show(
                "Windows has an installed queue matching the Brother HL-L3210CW model.\n\n" +
                string.Join("\n\n", matches) +
                "\n\nNext step: confirm the printer itself is powered on and connected, then print a Windows test page manually when ready. " +
                "Finding a queue does not prove the printer can physically print. PrinterFix did not print or change any settings.",
                "Brother installation verification",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            StatusText.Text = $"Found {matches.Count} Windows queue match(es) for Brother HL-L3210CW. Review driver and port details.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Windows printer inventory could not be read: {ex.Message}\n\nTry refreshing devices or checking Windows printer settings.",
                "Brother installation verification",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            StatusText.Text = $"Brother verification could not complete: {ex.Message}";
        }
    }
}
