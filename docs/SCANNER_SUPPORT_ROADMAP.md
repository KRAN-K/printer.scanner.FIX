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

- `IScannerProvider`: implemented common discovery contract, ready to extend with health checks and supported actions.
- `WindowsScannerProvider`: implemented preliminary Windows Plug and Play inventory for likely non-ScanSnap imaging devices; definitive WIA/TWAIN capability checks remain future work.
- `ScanSnapProvider`: implemented a separate preliminary ScanSnap identity-detection path. Official ScanSnap Home SDK integration and diagnostics remain future work.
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

Implemented: `IScannerProvider`, `WindowsScannerProvider`, and a separate `ScanSnapProvider`. Both currently use read-only Windows Plug and Play WMI inventory, with ScanSnap names routed through the dedicated provider and labeled as awaiting ScanSnap Home integration. A read-only registry check also reports ScanSnap Home uninstall registration and version when present; absence of a registry entry is explicitly inconclusive. Diagnosis reads Windows Plug and Play problem codes and interprets common Device Manager codes, reports signed-driver metadata and USB/network connection hints, and checks WIA service state for non-ScanSnap devices. For ScanSnap it also reads ScanSnap Home uninstall registration and lists matching ScanSnap/PFU/Ricoh Windows services and running processes when visible. These checks are read-only and do not prove scan readiness; generic imaging inventory can include non-scanner hardware, and vendor process/service names vary by release. Not implemented yet: official ScanSnap SDK integration, definitive WIA capability checks for compatible devices, scan execution, and scan-profile management. The Windows scanner settings shortcut remains available.


## ScanSnap SDK research update (2026-12-16)

Ricoh/PFU's current public SDK information identifies the ScanSnap SDK as the supported route for PC application integration with ScanSnap Home. The published PC integration matrix specifies ScanSnap Home 3.3.0 or later, Windows, and Microsoft Visual C# development. The currently listed PC models are iX2500, iX2400, iX1600, iX1400, iX1300, iX110, iX100, and SV600. The SDK is offered at no charge, but download requires vendor user registration and an application. The public SDK page does not establish that SDK binaries may be redistributed inside PrinterFix; do not bundle or redistribute them unless the current SDK agreement expressly permits it. Treat the SDK as an optional vendor-provided prerequisite until the agreement and API package have been reviewed.

The current vendor Windows compatibility table also distinguishes current and discontinued models. ScanSnap Home support is listed for current iX2500, iX2400, iX1300, iX100, and SV600 models; the discontinued-model page lists iX1600, iX1500, iX1400, iX500, S1300i, and S1100i. Model support varies by software and OS, so PrinterFix must not infer compatibility from the ScanSnap brand alone. At minimum, future diagnostics should identify exact model and Windows architecture/version before recommending software.

Official references:
- [Ricoh/PFU ScanSnap SDK overview](https://www.pfu.ricoh.com/scansnap/support/sdk/info-sdk.html)
- [Ricoh/PFU ScanSnap SDK request page](https://www.pfu-us.ricoh.com/scanners/sdk)
- [ScanSnap Windows compatibility — current models](https://scansnap-faq.pfu.ricoh.com/hc/en-us/articles/12744043736857-Windows)
- [ScanSnap Windows compatibility — discontinued models](https://scansnap-faq.pfu.ricoh.com/hc/en-us/articles/20358805131417-Windows-Discontinued-Models)
- [ScanSnap Home software overview](https://www.pfu.ricoh.com/global/scanners/scansnap/sshome/)
