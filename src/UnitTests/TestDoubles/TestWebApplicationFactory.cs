using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Parameterized base WebApplicationFactory for UI.Server integration tests.
/// Provides common configuration with SQLite in-memory and allows test-specific overrides.
/// </summary>
public abstract class TestWebApplicationFactory : WebApplicationFactory<UiServerWebApplicationMarker>
{
    protected virtual IDictionary<string, string?> GetConfigurationOverrides() => new Dictionary<string, string?>
    {
        ["ConnectionStrings:SqlConnectionString"] = "Data Source=:memory:",
        ["AI_OpenAI_ApiKey"] = "",
        ["AI_OpenAI_Url"] = "",
        ["AI_OpenAI_Model"] = "",
        ["APPLICATIONINSIGHTS_CONNECTION_STRING"] = ""
    };

    protected virtual void ConfigureServices(IServiceCollection services) { }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:SqlConnectionString", 
            GetConfigurationOverrides().TryGetValue("ConnectionStrings:SqlConnectionString", out var conn) ? conn : "Data Source=:memory:");
        
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(GetConfigurationOverrides());
        });

        builder.ConfigureServices(ConfigureServices);
    }
}