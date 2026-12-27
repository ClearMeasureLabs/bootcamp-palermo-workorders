using System.Net;
using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.UI.Shared;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// Playwright verification of the Blazor Web App (InteractiveAuto) STARTUP scenarios against
/// a real browser + the locally launched server (ServerFixture). InteractiveAuto has two
/// halves — server-side prerender (also covered headlessly by
/// IntegrationTests/Ui/BlazorWebAppStartupTests) and browser-side WebAssembly hand-off.
/// This suite proves the browser half: the hand-off script is served, WASM enhancement makes
/// the page interactive, and client-side routing works after the hand-off.
/// </summary>
[TestFixture]
public class BlazorWebAppStartupTests : AcceptanceTestBase
{
    private static readonly Regex HandOffScriptRegex =
        new("<script src=\"(?<src>[^\"]*blazor\\.web\\.[^\"]*\\.js)\"></script>", RegexOptions.Compiled);

    [Test]
    [Category("Smoke")]
    public async Task Home_ShouldBePrerendered_ServerSide_WhenRequestedWithoutJavaScript()
    {
        // Raw HTTP (no browser/JS): the server must prerender the component tree into the
        // HTML before any WebAssembly hand-off. This is the SSR half of InteractiveAuto.
        var client = TestHttpClientFactory.CreateInsecureClient();
        var response = await client.GetAsync($"{ServerFixture.ApplicationBaseUrl}/");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();

        // Prerendered Index content proves server-side rendering of Routes -> MainLayout -> Index.
        html.ShouldContain("TechBast Work Order System");
        // The unified hand-off script must be referenced (fingerprinted by @Assets).
        html.ShouldContain("_framework/blazor.web.");
    }

    [Test]
    [Category("Smoke")]
    public async Task HandOffScript_ShouldBeServed_WhenRequested()
    {
        // Classic InteractiveAuto pitfall: _framework/blazor.web.js 404s (e.g. UseStaticFiles
        // + plain src) and the hand-off silently never happens. Resolve the fingerprinted URL
        // from the prerendered document and assert it is actually served by the real server.
        var client = TestHttpClientFactory.CreateInsecureClient();
        var root = await client.GetAsync($"{ServerFixture.ApplicationBaseUrl}/");
        var html = await root.Content.ReadAsStringAsync();

        var match = HandOffScriptRegex.Match(html);
        match.Success.ShouldBeTrue("prerendered document must reference the blazor.web.js hand-off script");

        var scriptUri = new Uri(new Uri(ServerFixture.ApplicationBaseUrl), match.Groups["src"].Value);
        var response = await client.GetAsync(scriptUri);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_BecomeInteractive_AfterWebAssemblyHandOff()
    {
        // Browser half of the hand-off: after navigation + WebAssembly enhancement, an
        // interactive control (the layout dark-mode toggle) must respond. A theme flip is
        // driven by a WASM event handler, so observing it proves the hand-off completed.
        await Page.GotoAsync("/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var toggle = Page.GetByTestId(nameof(MainLayout.Elements.DarkModeToggle));
        await toggle.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 90_000 });

        var initial = await Page.EvaluateAsync<string>(
            "() => document.documentElement.getAttribute('data-theme')");
        initial.ShouldNotBeNull();

        await Click(nameof(MainLayout.Elements.DarkModeToggle));
        await Page.WaitForFunctionAsync(
            "(t) => document.documentElement.getAttribute('data-theme') !== t",
            initial);

        var after = await Page.EvaluateAsync<string>(
            "() => document.documentElement.getAttribute('data-theme')");
        after.ShouldNotBe(initial);
    }

    [Test]
    public async Task Should_RouteClientSide_AfterHandOff_WithoutFullReload()
    {
        // After the hand-off, navigation must be client-side (SPA) — a full page reload would
        // wipe JS state. Set a marker, click a nav link, and assert the marker survives, which
        // proves Blazor client-side routing rather than a document reload.
        await LoginAsCurrentUser();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Page.EvaluateAsync("() => { window.__blazorStartupMarker = 'alive'; }");

        await Click(nameof(NavMenu.Elements.Settings));
        await Page.WaitForURLAsync("**/settings");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var marker = await Page.EvaluateAsync<string>(
            "() => window.__blazorStartupMarker ?? 'gone'");
        marker.ShouldBe("alive");
    }
}