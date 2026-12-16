using System.Windows;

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
        }

        MessageBox.Show(string.Join(Environment.NewLine, report),
            "Scanner diagnosis", MessageBoxButton.OK, MessageBoxImage.Information);
        StatusText.Text = $"Read-only scanner checks completed for '{selected.Name}'. No device settings were changed.";
    }
}
