using System.Diagnostics;
using System.Management;
using System.ServiceProcess;

namespace PrinterFix;

public static class ScannerDiagnosticsService
{
    public static string CreateReport(ScannerDevice device)
    {
        var lines = new List<string>
        {
            "SCANNER DEVICE CHECK",
            $"Name: {device.Name}",
            $"Manufacturer: {device.Manufacturer}",
            $"Windows Plug and Play status: {device.Status}",
            $"Device identifier: {(string.IsNullOrWhiteSpace(device.DeviceId) ? "Not exposed" : device.DeviceId)}",
            "",
            "SCAN READINESS",
            "Windows Plug and Play detection confirms an enumerated device only. It does not prove that scanning is ready or that a test scan will work."
        };

        AppendWindowsDeviceDetails(lines, device);

        if (IsScanSnap(device))
            AddScanSnapChecks(lines);
        else
            lines.Add("Vendor-specific scanner software and scan-interface checks are not yet implemented for this model.");

        lines.Add("");
        lines.Add("No settings, services, drivers, queues, or scanner profiles were changed.");
        return string.Join(Environment.NewLine, lines);
    }


    private static void AppendWindowsDeviceDetails(List<string> lines, ScannerDevice device)
    {
        lines.Add("");
        lines.Add("WINDOWS DEVICE AND DRIVER DETAILS (read-only)");
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, ConfigManagerErrorCode, Service, ClassGuid FROM Win32_PnPEntity");
            using var results = searcher.Get();
            ManagementObject? match = null;
            foreach (ManagementObject item in results)
            {
                var id = Convert.ToString(item.GetPropertyValue("DeviceID")) ?? string.Empty;
                var pnpId = Convert.ToString(item.GetPropertyValue("PNPDeviceID")) ?? string.Empty;
                if (string.Equals(id, device.DeviceId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(pnpId, device.DeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    match = item;
                    break;
                }
                item.Dispose();
            }

            if (match is null)
            {
                lines.Add("Windows did not return additional Plug and Play details for this device.");
                return;
            }

            using (match)
            {
                var code = Convert.ToInt32(match.GetPropertyValue("ConfigManagerErrorCode") ?? 0);
                var service = Convert.ToString(match.GetPropertyValue("Service")) ?? "Not reported";
                var classGuid = Convert.ToString(match.GetPropertyValue("ClassGuid")) ?? "Not reported";
                lines.Add($"Windows problem code: {code} ({DescribeProblemCode(code)})");
                lines.Add($"Device service: {service}");
                lines.Add($"Device class GUID: {classGuid}");
            }
        }
        catch (Exception ex)
        {
            lines.Add($"Windows device details unavailable: {ex.Message}");
        }

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, DriverProviderName, DriverVersion, DriverDate, InfName, IsSigned, Signer FROM Win32_PnPSignedDriver");
            using var results = searcher.Get();
            var found = false;
            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    var id = Convert.ToString(item.GetPropertyValue("DeviceID")) ?? string.Empty;
                    if (!string.Equals(id, device.DeviceId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    found = true;
                    lines.Add($"Driver provider: {Convert.ToString(item.GetPropertyValue("DriverProviderName")) ?? "Not reported"}");
                    lines.Add($"Driver version: {Convert.ToString(item.GetPropertyValue("DriverVersion")) ?? "Not reported"}");
                    lines.Add($"Driver date: {Convert.ToString(item.GetPropertyValue("DriverDate")) ?? "Not reported"}");
                    lines.Add($"Driver INF: {Convert.ToString(item.GetPropertyValue("InfName")) ?? "Not reported"}");
                    lines.Add($"Driver signed: {Convert.ToString(item.GetPropertyValue("IsSigned")) ?? "Not reported"}");
                    lines.Add($"Driver signer: {Convert.ToString(item.GetPropertyValue("Signer")) ?? "Not reported"}");
                    break;
                }
            }
            if (!found) lines.Add("No matching signed-driver record was returned by Windows.");
        }
        catch (Exception ex)
        {
            lines.Add($"Driver metadata unavailable: {ex.Message}");
        }
    }

    private static string DescribeProblemCode(int code) => code switch
    {
        0 => "device is working normally",
        10 => "device could not start",
        18 => "reinstall the device drivers",
        22 => "device is disabled",
        28 => "drivers are not installed",
        31 => "Windows could not load the required drivers",
        43 => "Windows stopped the device after reporting a problem",
        45 => "device is not currently connected",
        24 => "device is not present, not working correctly, or does not have all drivers installed",
        _ => "see Device Manager for the vendor-specific explanation"
    };

    private static void AddScanSnapChecks(List<string> lines)
    {
        lines.Add("");
        lines.Add("SCANSNAP HOME");
        try
        {
            var installations = ScannerSoftwareDiscovery.FindScanSnapHome();
            if (installations.Count == 0)
                lines.Add("No ScanSnap Home uninstall registration found. This is inconclusive; custom or per-user installations may not register here.");
            else
                foreach (var app in installations)
                    lines.Add($"Installed registration: {app.Name} | Version: {app.Version} | Publisher: {app.Publisher}");
        }
        catch (Exception ex)
        {
            lines.Add($"Could not inspect ScanSnap Home registrations: {ex.Message}");
        }

        lines.Add("");
        lines.Add("RELATED WINDOWS SERVICES (read-only)");
        try
        {
            var services = ServiceController.GetServices();
            var matches = services
                .Where(service => ContainsAny(service.ServiceName, "scansnap", "pfu", "ricoh") ||
                                  ContainsAny(service.DisplayName, "scansnap", "pfu", "ricoh"))
                .OrderBy(service => service.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (matches.Count == 0)
                lines.Add("No service with a ScanSnap/PFU/Ricoh name was found. Some ScanSnap components may not run as Windows services.");
            else
                foreach (var service in matches)
                {
                    using (service)
                    {
                        try { lines.Add($"{service.DisplayName} ({service.ServiceName}): {service.Status}"); }
                        catch (Exception ex) { lines.Add($"{service.DisplayName}: status unavailable ({ex.Message})"); }
                    }
                }
            foreach (var service in services.Except(matches)) service.Dispose();
        }
        catch (Exception ex)
        {
            lines.Add($"Could not enumerate Windows services: {ex.Message}");
        }

        lines.Add("");
        lines.Add("RELATED RUNNING PROCESSES (read-only)");
        try
        {
            var matches = new List<string>();
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (ContainsAny(process.ProcessName, "scansnap", "pfu", "ricoh"))
                            matches.Add(process.ProcessName);
                    }
                    catch { /* Process may exit or deny access during inventory. */ }
                }
            }
            var names = matches.Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
            lines.Add(names.Count == 0 ? "No matching ScanSnap/PFU/Ricoh process was visible at the time of this check." : string.Join(", ", names));
        }
        catch (Exception ex)
        {
            lines.Add($"Could not enumerate running processes: {ex.Message}");
        }

        lines.Add("");
        lines.Add("ScanSnap does not provide a generic TWAIN/ISIS driver path. These checks do not replace the official ScanSnap Home application or its SDK and do not verify scan capability.");
    }

    private static bool IsScanSnap(ScannerDevice device) =>
        ContainsAny(device.Name, "ScanSnap") ||
        (ContainsAny(device.Manufacturer, "PFU") && ContainsAny(device.Name, "scanner"));

    private static bool ContainsAny(string? value, params string[] terms) =>
        !string.IsNullOrWhiteSpace(value) &&
        terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}
