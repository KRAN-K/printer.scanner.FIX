# Printer Identification

## Current behavior

PrinterFix's selected-printer diagnosis reads the Windows queue name and installed driver name from the local Windows printer inventory. It uses those strings to produce a likely manufacturer and, where a recognizable token exists, a model hint.

The current heuristic recognizes Brother, HP, Canon, Epson, Ricoh, Lexmark, Xerox, Kyocera, Sharp, and OKI naming patterns. A single-vendor match is labeled as an indication, not hardware attestation. If queue and driver text point to different vendors, the result is marked ambiguous. Missing evidence remains unknown.

## Safety and limitations

- No printer discovery packets, port scans, or device configuration changes are performed by this identification step.
- Queue and driver names can be generic, customized, stale, shared, or supplied by a print server.
- A model hint is not proof that the physical printer matches that model.
- A vendor match does not prove the correct driver is installed or that printing works.
- The Brother HL-L3210CW installation verification remains a separate, model-specific check.

## Automated checks

The `tests/PrinterFix.Tests` project exercises representative Brother, Canon, and HP naming patterns, conflicting vendor evidence, unknown devices, and false-positive prevention. The Windows Actions workflow runs these tests before building and publishing the desktop application.

## Next steps

1. Expand the model token catalog using actual Windows driver strings from supported printer families.
2. Read-only PnP correlation is now shown when a printer queue exposes a matching `PNPDeviceID`; queues without one are reported as inconclusive (common for network/shared queues). PnP manufacturer, device class, and Device Manager problem code remain separate evidence from queue/driver text.
3. Add manual hardware test cases for USB, Wi-Fi, WSD, shared queues, and print-server queues.
4. Keep exact model-specific repair actions gated on sufficient evidence and explicit user confirmation.
