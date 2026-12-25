using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UnitTests.UI.Server;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// Same as <see cref="ApiKeyProtectedWebApplicationFactory"/> with feature flags for diagnostics tests.
/// </summary>
public sealed class DiagnosticsApiKeyProtectedWebApplicationFactory : TestWebApplicationFactory
{
    protected override IDictionary<string, string?> GetConfigurationOverrides() => new Dictionary<string, string?>
    {
        ["ConnectionStrings:SqlConnectionString"] = "Data Source=:memory:",
        ["AI_OpenAI_ApiKey"] = "",
        ["AI_OpenAI_Url"] = "",
        ["AI_OpenAI_Model"] = "",
        ["APPLICATIONINSIGHTS_CONNECTION_STRING"] = "",
        ["ApiKeyAuthentication:Enabled"] = "true",
        ["ApiKeyAuthentication:ValidationKey"] = ApiKeyProtectedWebApplicationFactory.TestApiKey,
        ["FeatureFlags:SampleFeatureA"] = "true",
        ["FeatureFlags:SampleFeatureB"] = "false"
    };
}
