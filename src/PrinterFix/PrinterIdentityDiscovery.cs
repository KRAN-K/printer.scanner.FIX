using System.Text.RegularExpressions;

namespace PrinterFix;

public sealed record PrinterIdentity(
    string Manufacturer,
    string ModelHint,
    string Confidence,
    IReadOnlyList<string> Evidence);

public static class PrinterIdentityDiscovery
{
    private static readonly (string Vendor, string[] Tokens)[] Vendors =
    {
        ("Brother", new[] { "brother" }),
        ("HP", new[] { "hewlett-packard", "hewlett packard", "hp" }),
        ("Canon", new[] { "canon" }),
        ("Epson", new[] { "epson", "seiko" }),
        ("Ricoh", new[] { "ricoh", "gestetner", "savin", "lanier" }),
        ("Lexmark", new[] { "lexmark" }),
        ("Xerox", new[] { "xerox", "fuji xerox" }),
        ("Kyocera", new[] { "kyocera", "taskalfa", "ecosys" }),
        ("Sharp", new[] { "sharp" }),
        ("Samsung", new[] { "samsung" }),
        ("Dell", new[] { "dell" }),
        ("Zebra", new[] { "zebra" }),
        ("Pantum", new[] { "pantum" }),
        ("Toshiba", new[] { "toshiba" }),
        ("Konica Minolta", new[] { "konica minolta", "konica" }),
        ("OKI", new[] { "oki", "oki data" })
    };

    // Uses only the queue and driver strings already returned by Windows.
    // It does not treat a vendor match as proof of an exact model.
    public static PrinterIdentity Identify(string queueName, string driverName)
    {
        var evidence = new[] { queueName, driverName }
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var matchedVendors = Vendors
            .Where(vendor => evidence.Any(value => vendor.Tokens.Any(token =>
                Regex.IsMatch(value, $@"(?<![A-Z0-9]){Regex.Escape(token)}(?![A-Z0-9])",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))))
            .Select(vendor => vendor.Vendor)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var manufacturer = matchedVendors.Length switch
        {
            0 => "Unknown",
            1 => matchedVendors[0],
            _ => "Ambiguous (" + string.Join(", ", matchedVendors) + ")"
        };

        var modelHint = FindModelHint(evidence);
        var confidence = matchedVendors.Length == 1
            ? (modelHint == "Not identified" ? "Manufacturer indication only" : "Manufacturer and model hint")
            : matchedVendors.Length > 1 ? "Ambiguous vendor evidence" : "Insufficient evidence";

        var notes = new List<string>
        {
            "Windows queue name and installed driver name inspected."
        };
        if (matchedVendors.Length == 1)
            notes.Add("Vendor token matched in the queue or driver text; this is a heuristic, not hardware attestation.");
        if (modelHint != "Not identified")
            notes.Add("Model hint was extracted from a recognizable model-style token.");

        return new PrinterIdentity(manufacturer, modelHint, confidence, notes);
    }

    private static string FindModelHint(IEnumerable<string> evidence)
    {
        // Deliberately conservative: only report explicit, recognizable model tokens.
        var patterns = new[]
        {
            @"\bHL-[A-Z0-9-]{3,}\b",
            @"\bMFC-[A-Z0-9-]{3,}\b",
            @"\bDCP-[A-Z0-9-]{3,}\b",
            @"\bLJ\s*\d{3,}[A-Z0-9-]*\b",
            @"\bLaserJet\s+(?:Pro\s+)?[A-Z0-9-]{2,}\b",
            @"\bOfficeJet\s+(?:Pro\s+)?[A-Z0-9-]{2,}\b",
            @"\bPIXMA\s+[A-Z0-9-]{2,}\b",
            @"\bimageCLASS\s+[A-Z0-9-]{2,}\b",
            @"\bWF-[A-Z0-9-]{3,}\b",
            @"\bET-\d{3,}\b",
            @"\bWorkForce\s+[A-Z0-9-]{2,}\b",
            @"\bECOSYS\s+[A-Z0-9-]{2,}\b",
            @"\bTASKalfa\s+[A-Z0-9-]{2,}\b",
            @"\bMP\s+C?\d{3,}[A-Z0-9-]*\b",
            @"\bVersaLink\s+[A-Z0-9-]{2,}\b",
            @"\bWorkCentre\s+[A-Z0-9-]{2,}\b",
            @"\bML-[A-Z0-9-]{3,}\b",
            @"\bSL-M[A-Z0-9-]{3,}\b",
            @"\bZD[0-9]{2,}[A-Z0-9-]*\b",
            @"\bZT[0-9]{2,}[A-Z0-9-]*\b",
            @"\be-STUDIO\s+[A-Z0-9-]{2,}\b",
            @"\bbizhub\s+[A-Z0-9-]{2,}\b"
        };

        foreach (var value in evidence)
        foreach (var pattern in patterns)
        {
            var match = Regex.Match(value, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
                return match.Value.Trim();
        }

        return "Not identified";
    }
}
