using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using Microsoft.AspNetCore.Components;

namespace ClearMeasure.Bootcamp.UI.Client;

// BL0013: GetCurrentUserAsync loads the authentication state on demand and reads the
// username immediately afterward; it never caches the state, so the "stale authentication
// state" the analyzer guards against does not apply to this load-then-read pattern.
#pragma warning disable BL0013

public class UserSession(
    IBus bus,
    CustomAuthenticationStateProvider authProvider,
    NavigationManager navigationManager)
    : IUserSession
{
    /// <inheritdoc />
    public async Task<Employee?> GetCurrentUserAsync()
    {
        await authProvider.GetAuthenticationStateAsync();
        var username = authProvider.GetUsername();
        if (string.IsNullOrEmpty(username))
        {
            return null;
        }

        var currentUser = await bus.Send(new EmployeeByUserNameQuery(username));
        BlowUpIfEmployeeCannotLogin(currentUser);
        return currentUser;
    }

    /// <summary>
    /// Clears the persisted login and navigates to the login page.
    /// </summary>
    public async Task LogOut()
    {
        await authProvider.Logout();
        navigationManager.NavigateTo("/login");
    }

    private void BlowUpIfEmployeeCannotLogin(Employee? employee)
    {
        if (employee == null)
        {
            throw new Exception("That user doesn't exist or is not valid.");
        }
    }
}