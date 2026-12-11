namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// Catalog of application feature flags and their default enabled/disabled state.
/// Runtime configuration (the FeatureFlags section in appsettings) can override a
/// default; keys without a configuration entry fall back to the values here.
/// </summary>
public static class FeatureFlagCatalog
{
    /// <summary>Default enabled/disabled state for every known feature flag.</summary>
    public static IReadOnlyDictionary<string, bool> Defaults { get; } =
        new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
        {
            [FeatureFlagNames.WorkOrderPrint] = true,
            [FeatureFlagNames.QrCodes] = true
        };

    /// <summary>
    /// Resolves the default state of a flag. Unknown flags are disabled.
    /// </summary>
    public static bool IsEnabledByName(string flagName) =>
        Defaults.TryGetValue(flagName, out var enabled) && enabled;
}