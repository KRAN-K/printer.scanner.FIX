using System.Windows;
using System.ServiceProcess;

namespace PrinterFix;

public partial class MainWindow
{
    private void DiagnoseScanner_Click(object sender, RoutedEventArgs e)
    {
        if (ScannersList.SelectedItem is not ScannerDevice selected)
        {
            StatusText.Text = "Select a scanner first.";
            return;
        }

        var isScanSnap =
            selected.Name.Contains("ScanSnap", StringComparison.OrdinalIgnoreCase) ||
            selected.Manufacturer.Contains("PFU", StringComparison.OrdinalIgnoreCase);

        var report = new List<string>
        {
            $"Device: {selected.Name}",
            $"Manufacturer: {selected.Manufacturer}",
            $"Windows Plug and Play status: {selected.Status}",
            "",
            "What this check confirms:",
            "• Windows has an imaging/device record matching this scanner.",
            "• This inventory check does not prove the scanner can complete a scan."
        };

        report.Add("");
        report.Add("INSTALLED DEVICE DRIVER (READ-ONLY)");
        try
        {
            var driver = ScannerDriverDiscovery.FindDriver(selected.DeviceId);
            if (driver is null)
            {
                report.Add("No matching signed-driver inventory record was found. This is not conclusive for inbox or vendor-managed drivers.");
            }
            else
            {
                report.Add($"Provider: {driver.Provider}");
                report.Add($"Version: {driver.Version}");
                report.Add($"Driver date: {driver.Date}");
                report.Add($"INF package: {driver.InfName}");
                report.Add($"Digitally signed: {(driver.IsSigned ? "Yes" : "No")}");
                report.Add("Driver metadata is informational; it does not prove the driver is compatible or functioning.");
            }
        }
        catch (Exception ex)
        {
            report.Add($"Could not inspect installed driver metadata: {ex.Message}");
        }

        if (isScanSnap)
        {
            report.Add("");
            report.Add("SCAN SNAP SOFTWARE CHECK");
            try
            {
                var installations = ScannerSoftwareDiscovery.FindScanSnapHome();
                if (installations.Count == 0)
                {
                    report.Add("No ScanSnap Home uninstall registration was found.");
                    report.Add("This is not conclusive; a custom or per-user installation may not register here.");
                    report.Add("Install or repair the correct ScanSnap Home version using the official vendor installer.");
                }
                else
                {
                    foreach (var installation in installations)
                        report.Add($"• {installation.Name} — {installation.Version} ({installation.Publisher})");
                    report.Add("ScanSnap Home is registered in Windows, but communication and scanning have not been tested.");
                }
            }
            catch (Exception ex)
            {
                report.Add($"Could not inspect ScanSnap Home registration: {ex.Message}");
            }

            report.Add("");
            report.Add("ScanSnap uses its vendor software integration; generic TWAIN/ISIS troubleshooting is not applicable.");
            report.Add("PrinterFix does not change ScanSnap Home profiles, destinations, or settings.");
        }
        else
        {
            report.Add("");
            report.Add("NEXT CHECKS");
            report.Add("• Confirm the scanner is powered on and connected by USB or to the same network as this PC.");
            report.Add("• Open Windows scanner settings and confirm the device is available.");
            report.Add("• For a test scan, use Windows Scan or the scanner manufacturer's application.");
            report.Add("• If the device is missing or unavailable, install the current driver/software from its manufacturer.");
            report.Add("");
            report.Add("WINDOWS IMAGE ACQUISITION (WIA) SERVICE");
            try
            {
                using var wia = new ServiceController("stisvc");
                wia.Refresh();
                report.Add($"Still Image Acquisition service: {wia.Status}");
                report.Add(wia.Status == ServiceControllerStatus.Running
                    ? "The Windows imaging service is running; this alone does not confirm scanner communication."
                    : "The Windows imaging service is not running. If this scanner relies on WIA, start it through Windows Services after confirming no scan is in progress.");
            }
            catch (InvalidOperationException)
            {
                report.Add("Windows did not expose the Still Image Acquisition service on this PC.");
            }
            catch (Exception ex)
            {
                report.Add($"Could not inspect the WIA service: {ex.Message}");
            }
        }

        MessageBox.Show(string.Join(Environment.NewLine, report),
            "Scanner diagnosis", MessageBoxButton.OK, MessageBoxImage.Information);
        StatusText.Text = $"Read-only scanner checks completed for '{selected.Name}'. No device settings were changed.";
    }
}
