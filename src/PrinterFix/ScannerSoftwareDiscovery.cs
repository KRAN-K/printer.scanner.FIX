using Microsoft.Win32;

namespace PrinterFix;

public sealed record InstalledScannerSoftware(string Name, string Version, string Publisher);

public static class ScannerSoftwareDiscovery
{
    // Read-only lookup of Windows uninstall registrations. A missing entry is
    // not proof that ScanSnap Home is absent (portable/custom installs may differ).
    public static IReadOnlyList<InstalledScannerSoftware> FindScanSnapHome()
    {
        var matches = new List<InstalledScannerSoftware>();
        var roots = new[]
        {
            (RegistryHive.LocalMachine, RegistryView.Registry64),
            (RegistryHive.LocalMachine, RegistryView.Registry32),
            (RegistryHive.CurrentUser, RegistryView.Registry64),
            (RegistryHive.CurrentUser, RegistryView.Registry32)
        };

        foreach (var (hive, view) in roots)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = baseKey.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (uninstall is null) continue;

                foreach (var subKeyName in uninstall.GetSubKeyNames())
                {
                    try
                    {
                        using var app = uninstall.OpenSubKey(subKeyName);
                        if (app is null) continue;

                        var displayName = app.GetValue("DisplayName") as string;
                        if (string.IsNullOrWhiteSpace(displayName) ||
                            !displayName.Contains("ScanSnap Home", StringComparison.OrdinalIgnoreCase))
                            continue;

                        matches.Add(new InstalledScannerSoftware(
                            displayName.Trim(),
                            (app.GetValue("DisplayVersion") as string ?? "Version not listed").Trim(),
                            (app.GetValue("Publisher") as string ?? "Publisher not listed").Trim()));
                    }
                    catch (UnauthorizedAccessException) { }
                    catch (System.Security.SecurityException) { }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
        }

        return matches
            .GroupBy(item => $"{item.Name}|{item.Version}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
