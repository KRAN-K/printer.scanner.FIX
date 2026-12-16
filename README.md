# PrinterFix

A Windows desktop utility for installing, diagnosing, and repairing printers and scanners.

## Device support goals

PrinterFix is intended to grow into a unified Windows printer **and scanner** troubleshooting tool. Scanner support is a core part of the product roadmap, not an afterthought.

### First printer target
- Brother HL-L3210CW (USB and network printer setup, status checks, queue repair, test-page workflow)
- Note: the HL-L3210CW is printer-only and has no scanner hardware.

### Scanner roadmap
- **Priority: Fujitsu/Ricoh ScanSnap devices.** Add dedicated detection, health checks, software/driver checks, and guided repair workflows for ScanSnap scanners.
- Also plan support for multifunction printer/scanner devices from Brother, HP, Canon, and Epson.
- Build scanner support behind a provider-based architecture so ScanSnap-specific integration can coexist with Windows WIA/TWAIN-compatible scanners.
- Prefer official manufacturer software, drivers, and documented interfaces. Do not silently replace ScanSnap Home settings, profiles, destinations, or firmware.
- Scanner capabilities will be detected separately from printer queues; a printer-only device must never be presented as having a scanner.

See [Scanner support roadmap](docs/SCANNER_SUPPORT_ROADMAP.md) for the planned architecture and feature stages.

## Technology
- C# / WPF
- .NET 10
- Windows 10/11
- Windows print subsystem, with scanner integrations added through dedicated providers

## Safety
PrinterFix will never silently download or install third-party drivers. Driver and scanner software packages must come from the device manufacturer's official support site, and installation will require an explicit user action and Windows elevation when needed. Repair actions should preserve existing ScanSnap profiles and user configuration.

## Build
Open `src/PrinterFix/PrinterFix.csproj` in Visual Studio 2026 or run:
```powershell
dotnet build src/PrinterFix/PrinterFix.csproj
```

## Status
The Windows desktop app can enumerate printer queues, diagnose common queue faults, inspect/restart Print Spooler, request cancellation of selected printer jobs, and generate read-only Wi-Fi interface/IP reports. The Brother installation guide walks users through USB or Wi-Fi setup, links to the official Brother downloads page only on request, and leaves package download and installation under the user's control. A separate **Verify Brother installation** action performs a read-only check for an installed HL-L3210CW queue or driver, reports its Windows queue status, driver and port, and selects the matching queue for further diagnosis; it does not print or alter configuration. It also includes guided Brother HL-L3210CW USB/Wi-Fi installation steps, guided Android printing setup, and direct links to Brother iPrint&Scan and Brother’s model-specific wireless setup guidance. Wi-Fi diagnostics do not modify network settings. Scanner discovery now uses separate `WindowsScannerProvider` and `ScanSnapProvider` implementations behind `IScannerProvider`. Both currently perform preliminary, read-only Windows Plug and Play inventory; the ScanSnap path labels detected devices as awaiting ScanSnap Home integration. Selecting a discovered scanner and choosing **Diagnose selected scanner** produces a read-only report with Windows Plug and Play problem-code interpretation and signed-driver metadata (provider, version, date, INF and signature status) when Windows exposes them. For ScanSnap devices it includes registered ScanSnap Home name/version details when available and explicitly avoids generic TWAIN/ISIS repair advice; for other imaging devices it provides connection and Windows Scan guidance. PrinterFix does not modify scanner settings, ScanSnap Home profiles, destinations, or configuration. A missing registry entry is not conclusive. These checks do not yet prove scan readiness, communicate with ScanSnap Home, or run a test scan.
