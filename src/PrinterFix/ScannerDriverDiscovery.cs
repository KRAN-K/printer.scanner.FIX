using System.Management;

namespace PrinterFix;

public sealed record ScannerDriverInfo(
    string Provider,
    string Version,
    string Date,
    string InfName,
    bool IsSigned);

public static class ScannerDriverDiscovery
{
    // Read-only lookup. A missing signed-driver record is not proof that no driver exists:
    // some inbox, vendor, or virtual devices expose driver metadata differently.
    public static ScannerDriverInfo? FindDriver(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return null;

        var escapedId = deviceId.Replace("\\", "\\\\").Replace("'", "\\'");
        using var searcher = new ManagementObjectSearcher(
            "SELECT DriverProviderName, DriverVersion, DriverDate, InfName, IsSigned " +
            "FROM Win32_PnPSignedDriver WHERE DeviceID = '" + escapedId + "'");

        using var results = searcher.Get();
        foreach (ManagementObject item in results)
        {
            using (item)
            {
                var date = Read(item, "DriverDate");
                if (!string.IsNullOrWhiteSpace(date))
                {
                    try { date = ManagementDateTimeConverter.ToDateTime(date).ToString("yyyy-MM-dd"); }
                    catch (FormatException) { /* Keep the raw WMI date if it cannot be parsed. */ }
                }

                var signedValue = item.GetPropertyValue("IsSigned");
                var isSigned = signedValue is bool value && value;

                return new ScannerDriverInfo(
                    EmptyFallback(Read(item, "DriverProviderName"), "Unknown"),
                    EmptyFallback(Read(item, "DriverVersion"), "Unknown"),
                    EmptyFallback(date, "Unknown"),
                    EmptyFallback(Read(item, "InfName"), "Unknown"),
                    isSigned);
            }
        }

        return null;
    }

    private static string Read(ManagementBaseObject item, string property) =>
        Convert.ToString(item.GetPropertyValue(property))?.Trim() ?? string.Empty;

    private static string EmptyFallback(string value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;
}
