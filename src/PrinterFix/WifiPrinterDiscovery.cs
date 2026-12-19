using System.IO;
using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PrinterFix;

public sealed record WifiPrinterCandidate(string Address, string Evidence, string OpenPorts);

public static class WifiPrinterDiscovery
{
    private static readonly int[] PrinterPorts = [9100, 631, 515, 5357];
    private static readonly int[] WebPorts = [80, 443];

    // Searches only directly connected Wi-Fi/Ethernet IPv4 subnet(s), capped at
    // 254 hosts per interface. It does not cross routers or change settings.
    public static async Task<IReadOnlyList<WifiPrinterCandidate>> DiscoverAsync(
        CancellationToken cancellationToken = default)
    {
        var ranges = NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
                              adapter.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet)
            .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
            .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork &&
                              address.IPv4Mask is not null)
            .Select(address => (Address: address.Address, Mask: address.IPv4Mask!))
            .Select(item => GetRange(item.Address, item.Mask))
            .Where(range => range is not null)
            .Distinct()
            .ToList();

        if (ranges.Count == 0)
            return [];

        using var gate = new SemaphoreSlim(32);
        var candidates = new System.Collections.Concurrent.ConcurrentBag<WifiPrinterCandidate>();
        var tasks = new List<Task>();

        foreach (var range in ranges)
        {
            foreach (var address in range!)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                tasks.Add(Task.Run(async () =>
                {
                    await gate.WaitAsync(cancellationToken);
                    try
                    {
                        var printerOpen = await ProbeAnyAsync(address, PrinterPorts, cancellationToken);
                        var webOpen = await ProbeAnyAsync(address, WebPorts, cancellationToken);
                        var pingResponded = await PingHostAsync(address, cancellationToken);
                        if (printerOpen.Count > 0)
                        {
                            candidates.Add(new WifiPrinterCandidate(
                                address.ToString(),
                                "Printer service detected — verify model",
                                string.Join(", ", printerOpen)));
                        }
                        else if (webOpen.Count > 0)
                        {
                            candidates.Add(new WifiPrinterCandidate(
                                address.ToString(),
                                "Network device with web service — check for Brother printer",
                                string.Join(", ", webOpen)));
                        }
                        else if (pingResponded)
                        {
                            candidates.Add(new WifiPrinterCandidate(
                                address.ToString(),
                                "Device responds on local network — check for printer",
                                "Ping"));
                        }
                    }
                    finally { gate.Release(); }
                }, cancellationToken));
            }
        }

        await Task.WhenAll(tasks);
        return candidates.OrderBy(item => item.Address, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IEnumerable<IPAddress>? GetRange(IPAddress address, IPAddress mask)
    {
        var ip = BinaryPrimitives.ReadUInt32BigEndian(address.GetAddressBytes());
        var maskValue = BinaryPrimitives.ReadUInt32BigEndian(mask.GetAddressBytes());
        var network = ip & maskValue;
        var broadcast = network | ~maskValue;
        var hostCount = (long)broadcast - network - 1;
        if (hostCount is < 1 or > 254)
            return null;

        var results = new List<IPAddress>((int)hostCount);
        for (uint current = network + 1; current < broadcast; current++)
        {
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, current);
            results.Add(new IPAddress(bytes));
        }
        return results;
    }

    private static async Task<bool> PingHostAsync(IPAddress address, CancellationToken cancellationToken)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(address, TimeSpan.FromMilliseconds(700));
            return reply.Status == IPStatus.Success;
        }
        catch (Exception ex) when (ex is PingException or OperationCanceledException or InvalidOperationException)
        {
            return false;
        }
    }

    private static async Task<List<int>> ProbeAnyAsync(
        IPAddress address, IEnumerable<int> ports, CancellationToken cancellationToken)
    {
        var open = new System.Collections.Concurrent.ConcurrentBag<int>();
        await Task.WhenAll(ports.Select(async port =>
        {
            using var client = new TcpClient();
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromMilliseconds(900));
                await client.ConnectAsync(address, port, timeout.Token);
                open.Add(port);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException or IOException)
            {
                // Closed or filtered ports are normal during local discovery.
            }
        }));
        return open.Order().ToList();
    }
}
