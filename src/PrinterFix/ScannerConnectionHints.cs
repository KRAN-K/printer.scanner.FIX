using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PrinterFix;

public static class ScannerConnectionHints
{
    public static IReadOnlyList<string> BuildReport(ScannerDevice device)
    {
        var report = new List<string>();
        var id = device.DeviceId ?? string.Empty;
        var isUsb = id.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase);
        var isNetwork = id.StartsWith("WSD\\", StringComparison.OrdinalIgnoreCase)
            || id.Contains("WSD", StringComparison.OrdinalIgnoreCase)
            || id.Contains("IP_", StringComparison.OrdinalIgnoreCase)
            || device.Name.Contains("network", StringComparison.OrdinalIgnoreCase)
            || device.Name.Contains("WSD", StringComparison.OrdinalIgnoreCase);

        report.Add("CONNECTION / TRANSPORT HINTS (READ-ONLY)");
        if (isUsb)
        {
            report.Add("Windows identifies this device through a USB Plug and Play identifier.");
            report.Add("Check that the USB cable is firmly connected, try a direct PC USB port (not a hub), and inspect Device Manager for USB or imaging-device warnings.");
            report.Add("The identifier does not prove the cable, port, or scanner is functioning.");
        }
        else if (isNetwork)
        {
            report.Add("The device identity contains a network/WSD-style hint; this is not definitive proof of its transport.");
            report.Add("Confirm the scanner and PC are on the same trusted local network, not an isolated guest Wi-Fi network.");
            report.Add("Avoid testing on a public network. PrinterFix does not scan the network or change firewall/router settings.");
        }
        else
        {
            report.Add("Windows did not provide a reliable USB or network transport hint for this device.");
            report.Add("Check the manufacturer's connection utility and confirm whether the device is connected by USB or Wi-Fi/Ethernet.");
        }

        if (!isNetwork)
            return report;

        report.Add("");
        report.Add("ACTIVE NETWORK ADAPTERS");
        try
        {
            var adapters = NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up
                    && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .ToList();

            if (adapters.Count == 0)
            {
                report.Add("No active network adapters were reported.");
            }
            else
            {
                foreach (var adapter in adapters)
                {
                    var addresses = adapter.GetIPProperties().UnicastAddresses
                        .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork
                            && !IPAddress.IsLoopback(address.Address))
                        .Select(address => address.Address.ToString())
                        .ToArray();
                    var gateways = adapter.GetIPProperties().GatewayAddresses
                        .Select(gateway => gateway.Address)
                        .Where(address => address.AddressFamily == AddressFamily.InterNetwork)
                        .Select(address => address.ToString())
                        .ToArray();

                    report.Add($"• {adapter.Name} ({adapter.NetworkInterfaceType})");
                    report.Add($"  IPv4: {(addresses.Length == 0 ? "None" : string.Join(", ", addresses))}");
                    report.Add($"  Gateway: {(gateways.Length == 0 ? "None" : string.Join(", ", gateways))}");
                }
            }
        }
        catch (NetworkInformationException ex)
        {
            report.Add($"Windows could not read network adapter details: {ex.Message}");
        }

        report.Add("These are local adapter details only. No device discovery packets or port probes were sent.");
        return report;
    }
}
