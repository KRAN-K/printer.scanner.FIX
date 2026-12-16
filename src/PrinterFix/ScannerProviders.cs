namespace PrinterFix;

public interface IScannerProvider
{
    string Name { get; }
    IReadOnlyList<ScannerDevice> Discover();
}

public sealed class WindowsScannerProvider : IScannerProvider
{
    public string Name => "Windows imaging";

    public IReadOnlyList<ScannerDevice> Discover() =>
        ScannerDiscoveryService.DiscoverWindowsScanners();
}

public sealed class ScanSnapProvider : IScannerProvider
{
    public string Name => "Ricoh ScanSnap";

    public IReadOnlyList<ScannerDevice> Discover() =>
        ScannerDiscoveryService.DiscoverScanSnapDevices();
}
