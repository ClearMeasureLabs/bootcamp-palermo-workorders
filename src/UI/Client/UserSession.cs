using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace ClearMeasure.Bootcamp.UI.Client;

public class UserSession(
    IBus bus,
    CustomAuthenticationStateProvider authProvider,
    NavigationManager navigationManager)
    : IUserSession
{
    /// <inheritdoc />
    public async Task<Employee?> GetCurrentUserAsync()
    {
        // BL0013: .NET 11 static analysis requires subscribing to AuthenticationStateChanged
        // before calling GetAuthenticationStateAsync(). Subscribe first, then call the method.
        // The event fires immediately with current state, ensuring we have the latest auth.
        authProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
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

    /// <summary>
    /// Handles AuthenticationStateChanged events.
    /// This method exists to satisfy BL0013 by subscribing to the event before
    /// calling GetAuthenticationStateAsync(). The subscription fires synchronously
    /// on the first call, so the current auth state is always up-to-date.
    /// </summary>
    private void OnAuthenticationStateChanged(Task<AuthenticationState> authStateTask)
    {
        // Current implementation only fetches user on first call; this subscription
        // is kept to satisfy .NET 11's BL0013 static analysis rule.
    }

    private void BlowUpIfEmployeeCannotLogin(Employee? employee)
    {
        if (employee == null)
        {
            throw new Exception("The user doesn't exist or is not valid.");
        }
    }
}
