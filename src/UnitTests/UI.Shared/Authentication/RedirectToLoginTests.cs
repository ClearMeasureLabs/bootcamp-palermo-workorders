using Bunit;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Authentication;

[TestFixture]
public class RedirectToLoginTests
{
    [Test]
    public async Task ShouldNavigateToLogin_WhenJsAvailableAndUserAnonymous()
    {
        await using var ctx = CreateContext(authenticated: false);
        ctx.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(null);

        ctx.Render<RedirectToLogin>();

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        navigation.Uri.ShouldContain("/login");
    }

    [Test]
    public async Task ShouldStay_WhenJsAvailableAndUserAuthenticated()
    {
        await using var ctx = CreateContext(authenticated: true);
        ctx.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult("tlovejoy");

        ctx.Render<RedirectToLogin>();

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        navigation.Uri.ShouldNotContain("/login");
    }

    [Test]
    public async Task ShouldNotNavigate_WhenPrerenderJsUnavailable()
    {
        await using var ctx = CreateContext(authenticated: false);
        ctx.JSInterop.Setup<string?>("localStorage.getItem", _ => true)
            .SetException(new InvalidOperationException("JavaScript interop calls cannot be issued at this time."));

        ctx.Render<RedirectToLogin>();

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        navigation.Uri.ShouldNotContain("/login");
    }

    private static BunitContext CreateContext(bool authenticated)
    {
        var ctx = new BunitContext();
        var store = new ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication.StubUserSessionStore
        {
            Username = authenticated ? "tlovejoy" : null
        };
        var auth = new CustomAuthenticationStateProvider(store);
        if (authenticated)
        {
            auth.Login("tlovejoy").GetAwaiter().GetResult();
        }

        ctx.Services.AddSingleton<AuthenticationStateProvider>(auth);
        ctx.Services.AddSingleton<IJSRuntime>(ctx.JSInterop.JSRuntime);
        ctx.Services.AddSingleton<ClearMeasure.Bootcamp.Core.IBus>(
            new ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.StubBus());
        ctx.Services.AddSingleton<Palermo.BlazorMvc.IUiBus>(
            new Palermo.BlazorMvc.MvcBus(Microsoft.Extensions.Logging.Abstractions.NullLogger<Palermo.BlazorMvc.MvcBus>.Instance));
        return ctx;
    }
}
