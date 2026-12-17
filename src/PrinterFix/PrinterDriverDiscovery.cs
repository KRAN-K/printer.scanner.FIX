using System.Management;

namespace PrinterFix;

public sealed record PrinterDriverInfo(
    string DriverName,
    string PortName,
    bool IsNetworkPrinter,
    bool IsShared,
    string? PrintProcessor,
    string? DataType,
    string? PnpDeviceId = null);

public static class PrinterDriverDiscovery
{
    // Reads Windows' installed printer queue inventory; makes no configuration changes.
    public static PrinterDriverInfo? FindPrinter(string queueName)
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, DriverName, PortName, Network, Shared, PrintProcessor, PrintJobDataType, PNPDeviceID FROM Win32_Printer");

        foreach (ManagementObject printer in searcher.Get())
        {
            using (printer)
            {
                var name = Convert.ToString(printer["Name"]);
                if (!string.Equals(name, queueName, StringComparison.OrdinalIgnoreCase))
                    continue;

                return new PrinterDriverInfo(
                    Convert.ToString(printer["DriverName"]) ?? "Unknown",
                    Convert.ToString(printer["PortName"]) ?? "Unknown",
                    printer["Network"] is bool network && network,
                    printer["Shared"] is bool shared && shared,
                    Convert.ToString(printer["PrintProcessor"]),
                    Convert.ToString(printer["PrintJobDataType"]),
                    Convert.ToString(printer["PNPDeviceID"]));
            }
        }

        return null;
    }
}
