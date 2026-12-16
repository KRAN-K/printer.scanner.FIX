using System.Management;

namespace PrinterFix;

public sealed record ScannerDevice(string Name, string Manufacturer, string Status, string DeviceId, int? ProblemCode = null, string DeviceClass = "");

public static class ScannerDiscoveryService
{
    // Windows Plug and Play inventory is read-only. It is a discovery hint, not
    // proof that a device can scan; vendor integrations and capability checks follow later.
    public static IReadOnlyList<ScannerDevice> DiscoverWindowsScanners() =>
        DiscoverDevices().Where(device => !IsScanSnap(device)).ToList();

    // ScanSnap is deliberately kept on its own provider path. It does not expose
    // generic TWAIN/ISIS drivers; this only detects its PnP identity for now.
    public static IReadOnlyList<ScannerDevice> DiscoverScanSnapDevices() =>
        DiscoverDevices()
            .Where(IsScanSnap)
            .Select(device => device with
            {
                Status = device.Status == "Present"
                    ? "Detected — ScanSnap Home integration pending"
                    : device.Status
            })
            .ToList();

    private static IReadOnlyList<ScannerDevice> DiscoverDevices()
    {
        var devices = new List<ScannerDevice>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, Manufacturer, Status, PNPClass, PNPDeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity " +
            "WHERE PNPClass = 'Image' OR Name LIKE '%scanner%' OR Name LIKE '%ScanSnap%'");

        using var results = searcher.Get();
        foreach (ManagementObject item in results)
        {
            using (item)
            {
                var name = Read(item, "Name");
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                if (ContainsAny(name, "webcam", "web camera", "integrated camera", "usb camera"))
                    continue;

                var manufacturer = Read(item, "Manufacturer");
                if (string.IsNullOrWhiteSpace(manufacturer))
                    manufacturer = "Unknown";

                var rawStatus = Read(item, "Status");
                var status = string.Equals(rawStatus, "OK", StringComparison.OrdinalIgnoreCase)
                    ? "Present"
                    : string.IsNullOrWhiteSpace(rawStatus) ? "Status unknown" : rawStatus;

                var rawProblemCode = item.GetPropertyValue("ConfigManagerErrorCode");
                int? problemCode = rawProblemCode is null ? null : Convert.ToInt32(rawProblemCode);

                devices.Add(new ScannerDevice(
                    name,
                    manufacturer,
                    status,
                    Read(item, "PNPDeviceID"),
                    problemCode,
                    Read(item, "PNPClass")));
            }
        }

        return devices
            .GroupBy(d => string.IsNullOrWhiteSpace(d.DeviceId) ? d.Name : d.DeviceId,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool IsScanSnap(ScannerDevice device) =>
        ContainsAny(device.Name, "ScanSnap") ||
        (ContainsAny(device.Manufacturer, "PFU") && ContainsAny(device.Name, "scanner"));

    private static string Read(ManagementBaseObject item, string property) =>
        Convert.ToString(item.GetPropertyValue(property))?.Trim() ?? string.Empty;

    private static bool ContainsAny(string value, params string[] terms) =>
        terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}
