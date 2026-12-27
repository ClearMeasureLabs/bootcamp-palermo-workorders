using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace ClearMeasure.Bootcamp.UI.Shared.Authentication;

/// <summary>
/// Sends an unauthenticated visitor to the login page after the browser session can be read.
/// </summary>
public partial class RedirectToLogin
{
    private bool _redirectChecked;

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [Inject] private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;

    [Inject] private IJSRuntime Js { get; set; } = null!;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_redirectChecked)
        {
            return;
        }

        // Prerender cannot read localStorage. Wait until JS is available so a hard
        // navigation to an authorized page can restore the saved login first.
        try
        {
            await Js.InvokeAsync<string?>("localStorage.getItem", "bootcamp.userSession.username");
        }
        catch (InvalidOperationException)
        {
            return;
        }
        catch (JSDisconnectedException)
        {
            return;
        }

        _redirectChecked = true;

        // BL0013: this redirect reads authentication state once after JS is available
        // and does not cache it, so the stale-state warning does not apply.
#pragma warning disable BL0013
        var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
        if (state.User.Identity?.IsAuthenticated != true)
        {
            NavigationManager.NavigateTo("/login");
        }
    }
}
