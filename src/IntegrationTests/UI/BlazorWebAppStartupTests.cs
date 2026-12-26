using System.Net;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Ui;

/// <summary>
/// Headless verification of the Blazor Web App (InteractiveAuto) STARTUP half that does
/// not need a browser: server-side prerender of the document + serving of the hand-off
/// script. The browser-side WASM hand-off itself is covered by the Playwright acceptance
/// tests (AcceptanceTests/Ui), which require a real browser.
/// </summary>
[TestFixture]
public class BlazorWebAppStartupTests
{
    private BlazorStartupWebApplicationFactory? _factory;
    private HttpClient? _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new BlazorStartupWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task Root_ShouldPrerenderBlazorWebAppDocument_WhenRequested()
    {
        var response = await _client!.GetAsync("/");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();

        // The server-rendered document must reference the Unified hand-off script
        // (rendered via the @Assets helper so MapStaticAssets serves it fingerprinted).
        html.ShouldContain("_framework/blazor.web.js");

        // Prerendered SSR content from the Index screen proves the component tree
        // rendered server-side (InteractiveAuto prerenders before any WASM hand-off).
        html.ShouldContain("TechBast Work Order System");
    }

    [Test]
    public async Task HandOffScript_ShouldBeServed_WhenRequested()
    {
        // MapStaticAssets must serve the framework hand-off script (the classic pitfall:
        // UseStaticFiles + plain src => 404 => InteractiveAuto silently never enhances).
        var response = await _client!.GetAsync("/_framework/blazor.web.js");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}