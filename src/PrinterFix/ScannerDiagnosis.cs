using System.Windows;
using System.Diagnostics;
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
            $"Windows device class: {(string.IsNullOrWhiteSpace(selected.DeviceClass) ? "Unknown" : selected.DeviceClass)}",
            $"Windows device problem code: {(selected.ProblemCode?.ToString() ?? "Not reported")}",
            "",
            "What this check confirms:",
            "• Windows has an imaging/device record matching this scanner.",
            "• This inventory check does not prove the scanner can complete a scan."
        };

        report.AddRange(ScannerConnectionHints.BuildReport(selected));

        report.Add("");
        report.Add("WINDOWS DEVICE HEALTH");
        if (selected.ProblemCode is null)
        {
            report.Add("Windows did not provide a device configuration problem code.");
        }
        else if (selected.ProblemCode == 0)
        {
            report.Add("Windows reports no Plug and Play configuration problem for this device.");
        }
        else
        {
            report.Add($"Windows reports problem code {selected.ProblemCode}: {DescribeDeviceProblem(selected.ProblemCode.Value)}");
            report.Add("This is a Windows device-manager finding, not a confirmed scanner hardware failure.");
        }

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

            AppendScanSnapRuntimeChecks(report);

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

    private static void AppendScanSnapRuntimeChecks(List<string> report)
    {
        report.Add("");
        report.Add("RELATED SCANSNAP / PFU / RICOH WINDOWS SERVICES (READ-ONLY)");
        var serviceMatches = new List<string>();
        try
        {
            foreach (var service in ServiceController.GetServices())
            {
                using (service)
                {
                    try
                    {
                        if (service.ServiceName.Contains("scansnap", StringComparison.OrdinalIgnoreCase) ||
                            service.ServiceName.Contains("pfu", StringComparison.OrdinalIgnoreCase) ||
                            service.ServiceName.Contains("ricoh", StringComparison.OrdinalIgnoreCase) ||
                            service.DisplayName.Contains("scansnap", StringComparison.OrdinalIgnoreCase) ||
                            service.DisplayName.Contains("pfu", StringComparison.OrdinalIgnoreCase) ||
                            service.DisplayName.Contains("ricoh", StringComparison.OrdinalIgnoreCase))
                            serviceMatches.Add($"{service.DisplayName} ({service.ServiceName}): {service.Status}");
                    }
                    catch (Exception ex)
                    {
                        serviceMatches.Add($"A matching service could not be inspected: {ex.Message}");
                    }
                }
            }
            report.Add(serviceMatches.Count == 0
                ? "No service with a ScanSnap/PFU/Ricoh name was found. Some components may not run as Windows services."
                : string.Join(Environment.NewLine, serviceMatches));
        }
        catch (Exception ex)
        {
            report.Add($"Could not enumerate Windows services: {ex.Message}");
        }

        report.Add("");
        report.Add("RELATED RUNNING SCANSNAP / PFU / RICOH PROCESSES (READ-ONLY)");
        var processMatches = new List<string>();
        try
        {
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (process.ProcessName.Contains("scansnap", StringComparison.OrdinalIgnoreCase) ||
                            process.ProcessName.Contains("pfu", StringComparison.OrdinalIgnoreCase) ||
                            process.ProcessName.Contains("ricoh", StringComparison.OrdinalIgnoreCase))
                            processMatches.Add(process.ProcessName);
                    }
                    catch { /* Process may exit or deny access during inventory. */ }
                }
            }
            var names = processMatches.Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
            report.Add(names.Count == 0
                ? "No matching ScanSnap/PFU/Ricoh process was visible during this check."
                : string.Join(", ", names));
        }
        catch (Exception ex)
        {
            report.Add($"Could not enumerate running processes: {ex.Message}");
        }
    }

    private static string DescribeDeviceProblem(int code) => code switch
    {
        1 => "The device is not configured correctly.",
        10 => "The device could not start.",
        12 => "The device cannot find enough free resources.",
        14 => "The device needs a restart.",
        18 => "Windows recommends reinstalling the device drivers.",
        19 => "Windows reports a configuration or registry problem.",
        22 => "The device is disabled.",
        24 => "The device is not present, is not working correctly, or does not have all its drivers installed.",
        28 => "Windows reports that drivers are not installed.",
        31 => "Windows could not load the required drivers.",
        32 => "A required driver service is disabled.",
        37 => "Windows could not initialize the device driver.",
        39 => "Windows could not load the device driver.",
        40 => "Windows could not access the device because service information is missing or invalid.",
        41 => "Windows loaded a driver but could not find the device.",
        43 => "Windows stopped the device because it reported a problem.",
        45 => "Windows considers the device disconnected.",
         _ => "Windows reports an unrecognized device problem code."
    };
}
