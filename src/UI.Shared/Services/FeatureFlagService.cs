using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Microsoft.Extensions.Configuration;

namespace ClearMeasure.Bootcamp.UI.Shared.Services;

/// <summary>
/// Resolves feature flag state for UI surfaces: the FeatureFlags configuration section
/// wins, otherwise the <see cref="FeatureFlagCatalog"/> default applies.
/// </summary>
public sealed class FeatureFlagService
{
    private readonly IConfiguration _configuration;

    public FeatureFlagService(IConfiguration configuration) => _configuration = configuration;

    public bool IsEnabled(string flagName)
    {
        var configured = _configuration[$"FeatureFlags:{flagName}"];
        if (bool.TryParse(configured, out var fromConfiguration))
        {
            return fromConfiguration;
        }

        return FeatureFlagCatalog.IsEnabledByName(flagName);
    }
}