using System.Management;

namespace PrinterFix.Scanners;

public sealed record ScannerDevice(
    string Name,
    string Manufacturer,
    string Status,
    string DeviceId);

public interface IScannerProvider
{
    IReadOnlyList<ScannerDevice> Discover();
}

/// <summary>
/// Discovers scanners exposed to Windows as Plug and Play imaging devices.
/// This is inventory only; it does not install drivers or alter scanner settings.
/// </summary>
public sealed class WindowsScannerProvider : IScannerProvider
{
    private const string ImagingClassGuid = "{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}";

    public IReadOnlyList<ScannerDevice> Discover()
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, Manufacturer, PNPDeviceID, Status, ClassGuid " +
            "FROM Win32_PnPEntity " +
            $"WHERE PNPClass = 'Image' OR ClassGuid = '{ImagingClassGuid}'");

        using var results = searcher.Get();
        return results
            .Cast<ManagementObject>()
            .Select(device => new ScannerDevice(
                Read(device, "Name") ?? "Unnamed imaging device",
                Read(device, "Manufacturer") ?? "Unknown manufacturer",
                Read(device, "Status") ?? "Unknown",
                Read(device, "PNPDeviceID") ?? string.Empty))
            .Where(device => !string.IsNullOrWhiteSpace(device.Name))
            .GroupBy(device => device.DeviceId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string? Read(ManagementBaseObject device, string property)
    {
        try { return device[property]?.ToString(); }
        catch (ManagementException) { return null; }
    }
}
