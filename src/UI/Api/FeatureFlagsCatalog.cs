using ClearMeasure.Bootcamp.Core.FeatureFlags;

namespace ClearMeasure.Bootcamp.UI.Api;

/// <summary>
/// Static in-memory catalog of application feature flags and their runtime enabled/disabled status.
/// </summary>
public static class FeatureFlagsCatalog
{
    /// <summary>
    /// All known feature flags and whether each is currently enabled.
    /// </summary>
    public static IReadOnlyDictionary<string, bool> All { get; } =
        CreateAll();

    private static IReadOnlyDictionary<string, bool> CreateAll()
    {
        var all = new Dictionary<string, bool>(StringComparer.Ordinal)
        {
            ["SampleFeatureA"] = true,
            ["SampleFeatureB"] = false
        };

        foreach (var (name, enabled) in FeatureFlagCatalog.Defaults)
        {
            all[name] = enabled;
        }

        return all;
    }
}