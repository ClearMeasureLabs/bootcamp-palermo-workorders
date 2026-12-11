using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.FeatureFlags;

[TestFixture]
public class FeatureFlagCatalogTests
{
    [Test]
    public void Defaults_Should_ContainQrCodesFlag_When_CatalogRead()
    {
        FeatureFlagCatalog.Defaults.ShouldContainKey(FeatureFlagNames.QrCodes);
    }

    [Test]
    public void Defaults_Should_ContainWorkOrderPrintFlag_When_CatalogRead()
    {
        FeatureFlagCatalog.Defaults.ShouldContainKey(FeatureFlagNames.WorkOrderPrint);
    }

    [Test]
    public void QrCodes_Should_DefaultToEnabled_When_CatalogRead()
    {
        FeatureFlagCatalog.Defaults[FeatureFlagNames.QrCodes].ShouldBeTrue();
        FeatureFlagCatalog.IsEnabledByName(FeatureFlagNames.QrCodes).ShouldBeTrue();
    }

    [Test]
    public void IsEnabledByName_Should_ReturnFalse_When_FlagIsUnknown()
    {
        FeatureFlagCatalog.IsEnabledByName("no-such-flag").ShouldBeFalse();
    }

    [Test]
    public void FlagNames_Should_BeKebabCase_When_Inspected()
    {
        FeatureFlagNames.QrCodes.ShouldBe("qr-codes");
        FeatureFlagNames.WorkOrderPrint.ShouldBe("work-order-print");
    }
}