using System.Management;

namespace PrinterFix;

public sealed record PrinterPnpInfo(
    string DeviceName,
    string Manufacturer,
    string DeviceId,
    string DeviceClass,
    uint? ProblemCode);

public static class PrinterPnpDiscovery
{
    // Correlates a Windows printer queue to its PnP record when Windows exposes
    // a PNPDeviceID. This is read-only and intentionally returns no match for
    // network queues that do not publish a local PnP identifier.
    public static PrinterPnpInfo? FindDevice(string? pnpDeviceId)
    {
        if (string.IsNullOrWhiteSpace(pnpDeviceId))
            return null;

        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, Manufacturer, DeviceID, PNPClass, ConfigManagerErrorCode FROM Win32_PnPEntity");

        foreach (ManagementObject device in searcher.Get())
        {
            using (device)
            {
                var deviceId = Convert.ToString(device["DeviceID"]);
                if (!string.Equals(deviceId, pnpDeviceId, StringComparison.OrdinalIgnoreCase))
                    continue;

                uint? problemCode = null;
                if (device["ConfigManagerErrorCode"] is not null)
                {
                    try { problemCode = Convert.ToUInt32(device["ConfigManagerErrorCode"]); }
                    catch { /* Keep an unreadable problem code unknown. */ }
                }

                return new PrinterPnpInfo(
                    Convert.ToString(device["Name"]) ?? "Unknown",
                    Convert.ToString(device["Manufacturer"]) ?? "Unknown",
                    deviceId ?? pnpDeviceId,
                    Convert.ToString(device["PNPClass"]) ?? "Not reported",
                    problemCode);
            }
        }

        return null;
    }
}
