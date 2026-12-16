# Scanner Support Roadmap

## Product direction

PrinterFix must support both printers and scanners. Scanner troubleshooting is a first-class product capability, with **Fujitsu/Ricoh ScanSnap as the first dedicated scanner family to target**. The current Brother HL-L3210CW remains the initial printer target; it is printer-only and must not be treated as a scanner.

## Design principles

1. Keep printer queue diagnostics independent from scanner discovery and repair.
2. Use a provider-based scanner layer so different vendors and Windows scanning standards can be supported without coupling the dashboard to one manufacturer's software.
3. Detect the actual scanner model and capabilities before offering actions.
4. Prefer official manufacturer applications, drivers, SDKs, and documented interfaces. Verify the supported integration route for each ScanSnap generation before implementation.
5. Never overwrite ScanSnap Home profiles, destinations, naming rules, presets, or other user configuration as part of an automatic repair.
6. Make potentially disruptive actions explicit, explain what they change, and request confirmation.

## Planned architecture

- `IScannerProvider`: common contract for discovery, device details, health checks, and supported actions.
- `WindowsScannerProvider`: Windows-native discovery and WIA/TWAIN capability checks where available.
- `ScanSnapProvider`: dedicated ScanSnap detection and diagnostics, integrating with officially supported ScanSnap software/interfaces where feasible.
- `ScannerDevice`: normalized model, connection, availability, driver/software state, and provider identity.
- Scanner diagnostics should report actionable findings without assuming that every scanner exposes the same status information.

Integration research confirmed an important vendor constraint: ScanSnap does not expose TWAIN or ISIS drivers, and ScanSnap Home is required as its scanner driver. PrinterFix must therefore not try to drive ScanSnap through a generic TWAIN/WIA path. Ricoh/PFU publishes a ScanSnap SDK for PC application integration with ScanSnap Home; its current published PC integration requirements specify ScanSnap Home 3.3.0 or later and a Windows C# development environment for listed supported models. SDK access requires user registration/download application. The next ScanSnap-specific implementation should evaluate that official SDK and its licensing/distribution terms before adding any SDK dependency. Generic Windows imaging discovery remains useful for other scanner brands, but it is not the ScanSnap integration strategy.

## Feature stages

### Stage 1 — Discovery and inventory
- Detect connected and installed scanners separately from printers.
- Identify ScanSnap model/family and connection state where Windows/manufacturer interfaces expose it.
- Show installed ScanSnap software and driver presence/version when safely readable.
- Clearly distinguish unsupported, disconnected, busy, and unavailable states.

### Stage 2 — ScanSnap diagnostics
- Check whether required ScanSnap software/services are present and running.
- Check common USB/network connectivity and Windows device state.
- Detect likely driver/software mismatch or missing components when evidence is available.
- Provide model-specific links to official support and downloads.
- Do not claim a scanner is broken solely because a generic Windows API cannot query a proprietary status field.

### Stage 3 — Guided repairs
- Offer safe actions such as opening the correct ScanSnap application, restarting a relevant service only after identifying it, and opening official driver/software support.
- Preserve ScanSnap Home profiles and settings.
- Require confirmation and elevation for service, driver, or system-level changes.

### Stage 4 — Scan workflows
- Add a guided test scan and scanner readiness checks.
- Where supported by the official integration route, expose scan-to-file and destination troubleshooting without replacing existing user workflows.
- Consider OCR and file organization only after reliable scanner detection and scan execution are established.

### Stage 5 — Broader scanner coverage
- Add multifunction devices and standalone scanners from Brother, HP, Canon, and Epson through Windows-native and vendor-specific providers.
- Add regression tests for different connection types and scanner generations.

## Current implementation status

Implemented first increment: preliminary, read-only scanner/imaging-device inventory using the Windows Plug and Play WMI class Win32_PnPEntity. The dashboard lists likely devices separately from printer queues and labels the result as preliminary. This is not a confirmed WIA/TWAIN scanner capability test and can include non-scanner imaging hardware on some systems. Not implemented yet: definitive scanner capability checks, ScanSnap-specific integration, ScanSnap Home/service diagnostics, scan execution, and scan-profile management. The Windows scanner settings shortcut remains available. This roadmap records the intended product direction; it is not a claim that these later features are already available.
