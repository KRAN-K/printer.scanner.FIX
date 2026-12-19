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


## Local network discovery

PrinterFix also has a user-triggered **Search Wi-Fi** action. It checks active Wi-Fi and Ethernet IPv4 interfaces and probes only the directly connected local subnet for common printer services (9100, 631, and 515), plus web ports (80 and 443) for neutral, unconfirmed network-device hints. Subnets larger than 254 hosts are skipped. Devices exposing a common printer service are highlighted red in the Available on Wi-Fi panel; web-only devices remain neutral. This is not model identification and does not add a Windows queue, install a driver, or modify network settings. The separate Refresh devices action reloads Windows-installed printers and preliminary scanner inventory.
