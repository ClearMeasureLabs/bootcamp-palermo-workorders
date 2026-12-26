using ClearMeasure.Bootcamp.IntegrationTests.Api;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.UI.Server;

[TestFixture]
public class ServerApplicationTests
{
    [Test]
    public void ShouldUseLearningTransportWhenLocalDbConnectionString()
    {
        ServerApplication.ShouldUseLearningTransport("Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=test")
            .ShouldBeTrue();
    }

    [Test]
    public void ShouldNotUseLearningTransportWhenSqlServerConnectionString()
    {
        ServerApplication.ShouldUseLearningTransport("server=localhost,1433;database=test")
            .ShouldBeFalse();
    }

    /// <summary>
    /// Host-construction smoke test: the Blazor Web App pipeline (RegisterServices +
    /// ConfigurePipeline, incl. MapStaticAssets + MapRazorComponents) must build without
    /// throwing. It is exercised through <see cref="Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory{TEntryPoint}"/>,
    /// the same mechanism the other UI.Server integration tests use: MapStaticAssets resolves
    /// its static-web-assets manifest from the entry assembly, which under <c>dotnet test</c>
    /// is the test host (no manifest). The factory anchors on UI.Server
    /// (<see cref="UiServerWebApplicationMarker"/>) so the manifest resolves exactly as in
    /// production, while still running the real BuildApplication/ConfigurePipeline path.
    /// </summary>
    [Test]
    public void ShouldBuildApplicationWithoutThrowing()
    {
        // A command-line value is read before services are registered, so an
        // APPLICATIONINSIGHTS_CONNECTION_STRING in the environment cannot switch the exporter on.
        using var factory = new SmokeTestWebApplicationFactory();

        // Accessing the test server forces full host construction (BuildApplication +
        // ConfigurePipeline). If registration or pipeline configuration threw, this would
        // surface here rather than on the first request.
        var server = factory.Server;
        server.ShouldNotBeNull();
    }

    /// <summary>
    /// Minimal <see cref="TestWebApplicationFactory"/> for the host-construction smoke test:
    /// SQLite in-memory + no external AI/telemetry dependencies, matching the original direct
    /// <c>BuildApplication</c> test's configuration intent.
    /// </summary>
    private sealed class SmokeTestWebApplicationFactory : TestWebApplicationFactory
    {
        protected override IDictionary<string, string?> GetConfigurationOverrides() => new Dictionary<string, string?>
        {
            ["ConnectionStrings:SqlConnectionString"] = "Data Source=:memory:",
            ["AI_OpenAI_ApiKey"] = "",
            ["AI_OpenAI_Url"] = "",
            ["AI_OpenAI_Model"] = "",
            ["APPLICATIONINSIGHTS_CONNECTION_STRING"] = ""
        };
    }
}
