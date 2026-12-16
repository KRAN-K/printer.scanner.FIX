using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PrinterFix;

public static class BrotherNetworkDiagnostics
{
    // Sends a small number of ICMP echo requests to the IP entered by the user.
    // This is a reachability check only; it does not scan ports or change settings.
    public static async Task<string> TestPrinterAddressAsync(string address)
    {
        if (!IPAddress.TryParse(address.Trim(), out var ip) ||
            ip.AddressFamily != AddressFamily.InterNetwork)
        {
            return "Enter a valid IPv4 address, such as 192.168.1.45.";
        }

        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, 1500);
            return reply.Status == IPStatus.Success
                ? $"The printer responded at {ip} ({reply.RoundtripTime} ms). This confirms network reachability only; it does not confirm the print service or driver."
                : $"No ping response from {ip}. Windows reports: {reply.Status}. The printer may still block ping; check its IP on the printer's network report and confirm both devices are on the same non-guest network.";
        }
        catch (PingException ex)
        {
            return $"Windows could not complete the ping test: {ex.InnerException?.Message ?? ex.Message}";
        }
        catch (Exception ex)
        {
            return $"The network reachability test failed: {ex.Message}";
        }
    }
}
