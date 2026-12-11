using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Services;

[TestFixture]
public class FeatureFlagServiceTests
{
    private static FeatureFlagService CreateService(params (string Key, string Value)[] overrides)
    {
        var builder = new ConfigurationBuilder();
        if (overrides.Length > 0)
        {
            builder.AddInMemoryCollection(overrides.ToDictionary(o => o.Key, o => (string?)o.Value));
        }

        return new FeatureFlagService(builder.Build());
    }

    [Test]
    public void IsEnabled_Should_UseCatalogDefault_When_NoConfigurationEntry()
    {
        var sut = CreateService();

        sut.IsEnabled(FeatureFlagNames.QrCodes).ShouldBeTrue();
        sut.IsEnabled(FeatureFlagNames.WorkOrderPrint).ShouldBeTrue();
    }

    [Test]
    public void IsEnabled_Should_PreferConfiguration_When_EntryExists()
    {
        var sut = CreateService(("FeatureFlags:qr-codes", "false"));

        sut.IsEnabled(FeatureFlagNames.QrCodes).ShouldBeFalse();
    }

    [Test]
    public void IsEnabled_Should_ReturnFalse_When_FlagIsUnknown()
    {
        var sut = CreateService();

        sut.IsEnabled("no-such-flag").ShouldBeFalse();
    }
}