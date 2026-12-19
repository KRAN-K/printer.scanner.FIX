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
The Windows desktop app can enumerate installed printer queues, diagnose common queue status flags, inspect and restart the Print Spooler with confirmation, request cancellation of selected printer jobs with confirmation, and generate read-only Wi-Fi interface/IP reports. It provides Windows printer/scanner settings shortcuts, Brother HL-L3210CW support links, and guided Android printing help. Printer diagnosis also derives cautious manufacturer and recognizable model hints from the Windows queue and driver names for Brother, HP, Canon, Epson, Ricoh, Lexmark, Xerox, Kyocera, Sharp, OKI, Samsung, Dell, Zebra, Pantum, Toshiba, and Konica Minolta; ambiguous or missing evidence is labeled rather than guessed. The Windows CI workflow runs unit tests for representative vendor/model patterns, conflicting evidence, unknown devices, and false-positive prevention before publishing. Scanner discovery uses separate `WindowsScannerProvider` and `ScanSnapProvider` implementations behind `IScannerProvider`; both currently use preliminary, read-only Windows Plug and Play inventory. Selecting a scanner and choosing **Diagnose selected scanner** produces a read-only report with Windows Plug and Play problem-code interpretation and signed-driver metadata when Windows exposes it. For ScanSnap devices, it also reports ScanSnap Home uninstall registration and matching Windows service/process names when visible. These checks do not establish scan readiness, communicate with ScanSnap Home, or run a test scan. PrinterFix does not modify scanner settings, drivers, ScanSnap Home profiles, destinations, or configuration. The Brother HL-L3210CW is printer-only and has no scanner hardware.

## Wi-Fi printer search and availability

Use **Search Wi-Fi** to inspect the directly connected local IPv4 networks for common printer services (RAW/JetDirect 9100, IPP 631, and LPD 515). Active Ethernet and Wi-Fi adapters are included so a desktop connected by cable can still find printers on the same LAN. Results with a common printer service are highlighted green; web-only devices are shown separately in a neutral gray and are not claimed to be printers. Installed printer and detected scanner rows also use green availability styling, with a pale-green selection state and dark readable text. The search is bounded to local subnets of at most 254 hosts per adapter, does not cross routers, and does not change network settings. A service response is a discovery hint, not proof of model, driver compatibility, or successful printing. **Refresh devices** separately reloads installed printer and scanner inventory.


## Updating from GitHub

The Windows app includes **Check updates**. The Windows build workflow publishes a versioned self-contained ZIP as a prerelease on the repository's GitHub Releases page. The app checks those releases, downloads the ZIP after confirmation, and uses a Windows elevation prompt to replace its installed files and restart. Keep the app in a writable installation folder or approve the elevation prompt when Windows requests it.
