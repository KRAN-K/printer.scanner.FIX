# PrinterFix

A Windows desktop utility for installing, diagnosing, and repairing printers and scanners.

## First supported device
- Brother HL-L3210CW (USB and network printer setup, status checks, queue repair, test page)
- Note: HL-L3210CW is a printer-only model; scanner workflows will be supported for multifunction devices.

## Technology
- C# / WPF
- .NET 10
- Windows 10/11
- Windows print subsystem, PowerShell and network discovery

## Safety
PrinterFix will never silently download or install third-party drivers. Driver packages must come from the device manufacturer's official support site, and installation will require an explicit user action and Windows elevation when needed.

## Build
Open `src/PrinterFix/PrinterFix.csproj` in Visual Studio 2026 or run:
```powershell
dotnet build src/PrinterFix/PrinterFix.csproj
```

## Status
Initial application scaffold. Device discovery and repair actions are being implemented incrementally.
