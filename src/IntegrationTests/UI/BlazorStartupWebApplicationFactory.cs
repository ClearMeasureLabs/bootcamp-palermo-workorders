using ClearMeasure.Bootcamp.IntegrationTests.Api;
using ClearMeasure.Bootcamp.UI.Server;

namespace ClearMeasure.Bootcamp.IntegrationTests.Ui;

/// <summary>
/// Minimal in-process UI.Server host for Blazor Web App startup verification.
/// Uses SQLite in-memory (Testing environment) so the SSR/prerender half of the
/// InteractiveAuto hand-off can be exercised headlessly without LocalDB or a browser.
/// API-key auth and rate limiting are intentionally left off so component routes (/)
/// are not gated during startup assertions.
/// </summary>
public sealed class BlazorStartupWebApplicationFactory : TestWebApplicationFactory
{
    protected override IDictionary<string, string?> GetConfigurationOverrides() => new Dictionary<string, string?>
    {
        // Shared in-memory SQLite (Cache=Shared) so TestingDatabaseStartupFilter's
        // EnsureCreated schema is visible to component queries during prerender —
        // private ":memory:" gives each connection a separate empty DB.
        ["ConnectionStrings:SqlConnectionString"] = WebApplicationTestingDatabase.SqliteSharedMemoryConnectionString,
        ["AI_OpenAI_ApiKey"] = "",
        ["AI_OpenAI_Url"] = "",
        ["AI_OpenAI_Model"] = "",
        ["APPLICATIONINSIGHTS_CONNECTION_STRING"] = "",
        ["ApiKeyAuthentication:Enabled"] = "false",
        ["ApiRateLimiting:Enabled"] = "false"
    };
}