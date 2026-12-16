using System.Management;

namespace PrinterFix;

public sealed record ScannerDevice(string Name, string Manufacturer, string Status, string DeviceId);

public static class ScannerDiscoveryService
{
    // Windows Plug and Play inventory is read-only. This is a discovery hint, not
    // proof that a device can scan; WIA/TWAIN and ScanSnap-specific checks follow later.
    public static IReadOnlyList<ScannerDevice> Discover()
    {
        var devices = new List<ScannerDevice>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, Manufacturer, Status, PNPClass, PNPDeviceID FROM Win32_PnPEntity " +
            "WHERE PNPClass = 'Image' OR Name LIKE '%scanner%' OR Name LIKE '%ScanSnap%'");

        using var results = searcher.Get();
        foreach (ManagementObject item in results)
        {
            using (item)
            {
                var name = Read(item, "Name");
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                // Avoid reporting webcams as document scanners.
                if (ContainsAny(name, "webcam", "web camera", "integrated camera", "usb camera"))
                    continue;

                var manufacturer = Read(item, "Manufacturer");
                if (string.IsNullOrWhiteSpace(manufacturer))
                    manufacturer = "Unknown";

                var rawStatus = Read(item, "Status");
                var status = string.Equals(rawStatus, "OK", StringComparison.OrdinalIgnoreCase)
                    ? "Present"
                    : string.IsNullOrWhiteSpace(rawStatus) ? "Status unknown" : rawStatus;

                devices.Add(new ScannerDevice(
                    name,
                    manufacturer,
                    status,
                    Read(item, "PNPDeviceID")));
            }
        }

        return devices
            .GroupBy(d => string.IsNullOrWhiteSpace(d.DeviceId) ? d.Name : d.DeviceId,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string Read(ManagementBaseObject item, string property) =>
        Convert.ToString(item.GetPropertyValue(property))?.Trim() ?? string.Empty;

    private static bool ContainsAny(string value, params string[] terms) =>
        terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}
