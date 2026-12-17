using PrinterFix;
using Xunit;

namespace PrinterFix.Tests;

public sealed class PrinterIdentityDiscoveryTests
{
    [Fact]
    public void IdentifiesBrotherModelFromQueueAndDriver()
    {
        var result = PrinterIdentityDiscovery.Identify(
            "Brother HL-L3210CW series",
            "Brother HL-L3210CW series");

        Assert.Equal("Brother", result.Manufacturer);
        Assert.Equal("HL-L3210CW", result.ModelHint);
        Assert.Equal("Manufacturer and model hint", result.Confidence);
    }

    [Fact]
    public void IdentifiesCanonPixmaFromDriver()
    {
        var result = PrinterIdentityDiscovery.Identify(
            "Office Printer",
            "Canon PIXMA TS6320");

        Assert.Equal("Canon", result.Manufacturer);
        Assert.Equal("PIXMA TS6320", result.ModelHint);
    }

    [Fact]
    public void IdentifiesHpLaserJetWithoutInventingAnExactQueueModel()
    {
        var result = PrinterIdentityDiscovery.Identify(
            "Front Office",
            "HP LaserJet Pro M404");

        Assert.Equal("HP", result.Manufacturer);
        Assert.Equal("LaserJet Pro M404", result.ModelHint);
    }

    [Fact]
    public void ReportsConflictingVendorEvidenceAsAmbiguous()
    {
        var result = PrinterIdentityDiscovery.Identify(
            "Brother Shared Queue",
            "Canon Generic Plus UFR II");

        Assert.StartsWith("Ambiguous", result.Manufacturer);
        Assert.Equal("Ambiguous vendor evidence", result.Confidence);
    }

    [Fact]
    public void DoesNotGuessVendorFromUnrelatedText()
    {
        var result = PrinterIdentityDiscovery.Identify(
            "Shipping label queue",
            "Generic text-only driver");

        Assert.Equal("Unknown", result.Manufacturer);
        Assert.Equal("Not identified", result.ModelHint);
        Assert.Equal("Insufficient evidence", result.Confidence);
    }

    [Fact]
    public void DoesNotTreatHpAsSubstringInsideAnotherWord()
    {
        var result = PrinterIdentityDiscovery.Identify(
            "Workshop Printer",
            "Generic printer driver");

        Assert.NotEqual("HP", result.Manufacturer);
    }
}
