using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;

namespace ClearMeasure.Bootcamp.AcceptanceTests.Authentication;

[TestFixture]
public class LoginTests : AcceptanceTestBase
{
    /// <summary>
    /// The employee &lt;option&gt; elements are rendered only after the Blazor WASM app
    /// boots interactively and the employee list loads. WaitForLoadStateAsync(NetworkIdle)
    /// does not guarantee that render has happened, so wait for the option itself.
    /// Options live inside a closed &lt;select&gt; and therefore have no bounding box —
    /// they are never "visible" to Playwright, so wait for Attached, not Visible.
    /// </summary>
    private static Task WaitForEmployeeOptionsRenderedAsync(ILocator employeeOption) =>
        employeeOption.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Attached,
            Timeout = 90_000
        });

    [Test]
    public void VerifySetup()
    {
        var homer = TestHost.NewDbContext().Set<Employee>().Single(employee =>
            employee.UserName == "hsimpson");

        homer.ShouldNotBeNull();
    }

    [Test]
    public async Task Should_DisplayUppercaseNames_InLoginDropdown()
    {
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var homerOption = userSelect.Locator("option[value='hsimpson']");
        await WaitForEmployeeOptionsRenderedAsync(homerOption);

        var placeholderOption = userSelect.Locator("option[value='']");
        await Expect(placeholderOption).ToHaveTextAsync("-- Select a parishioner or staff member --");
        await Expect(homerOption).ToHaveTextAsync("HOMER SIMPSON");

        // Seeded mixed-case FirstName/LastName must display ALL CAPS (login select only).
        var flandersOption = userSelect.Locator("option[value='nflanders']");
        await Expect(flandersOption).ToHaveTextAsync("NED FLANDERS");
    }

    [Test]
    public async Task Should_ExposeUserSelectIdMatchingLabelFor()
    {
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var homerOption = userSelect.Locator("option[value='hsimpson']");
        await WaitForEmployeeOptionsRenderedAsync(homerOption);

        await Expect(userSelect).ToHaveAttributeAsync("id", nameof(Login.Elements.User));
        await Expect(Page.Locator($"label[for='{Login.Elements.User}']")).ToBeAttachedAsync();
    }

    [Test]
    public async Task Should_LoginSuccessfully_UsingUsernameValue_NotDisplayLabel()
    {
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var homerOption = userSelect.Locator("option[value='hsimpson']");
        await WaitForEmployeeOptionsRenderedAsync(homerOption);
        await Expect(homerOption).ToHaveTextAsync("HOMER SIMPSON");

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await SubmitLoginUntilSignedInAsync(userSelect, "hsimpson", welcomeTextLocator);
        await Expect(welcomeTextLocator).ToHaveTextAsync("Welcome hsimpson!");
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Should_ShowFullNameWithMiddleName_WhenEmployeeHasMiddleName()
    {
        var userName = $"middle_{Guid.NewGuid():N}";
        await using (var context = TestHost.NewDbContext())
        {
            var employee = new Employee(userName, "First", "Last", $"{userName}@example.com")
            {
                MiddleName = "Middle"
            };
            employee.AddRole(new Role("admin", true, true));
            context.Add(employee);
            await context.SaveChangesAsync();
        }

        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        await WaitForEmployeeOptionsRenderedAsync(userSelect.Locator($"option[value='{userName}']"));

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await SubmitLoginUntilSignedInAsync(userSelect, userName, welcomeTextLocator);
        await Expect(welcomeTextLocator).ToHaveTextAsync("Welcome First Middle Last!");
    }

    [Test]
    public async Task Should_ShowLoginLinkWithBlinkClass_WhenAnonymous()
    {
        await EnsureAnonymousHomeAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToBeVisibleAsync();
        await Expect(loginLink).ToHaveClassAsync(new Regex("login-link-blink"));
        await Expect(loginLink).ToHaveAttributeAsync("id", "login-link-blink");
        await Expect(loginLink).ToHaveAttributeAsync("href", "/login");
        await Expect(loginLink).ToHaveTextAsync("Login");
    }

    [Test]
    public async Task Should_ExposeBlinkIdOnSameHeaderAnchorAsTestId_WhenAnonymous()
    {
        await EnsureAnonymousHomeAsync();

        var byId = Page.Locator("#login-link-blink");
        await Expect(byId).ToHaveCountAsync(1);
        await Expect(byId).ToBeVisibleAsync();
        await Expect(byId).ToHaveAttributeAsync("data-testid", nameof(LoginLink.Elements.LoginLink));
        await Expect(byId).ToHaveClassAsync(new Regex("login-link-blink"));
        await Expect(byId).ToHaveAttributeAsync("href", "/login");
    }

    // NOTE: Retry intentionally kept — this test samples the CSS blink animation's
    // computed opacity over 3s; animation phase/timing under load is inherently
    // nondeterministic, unlike the other (static DOM) login tests.
    [Test, Retry(2)]
    public async Task Should_AnimateLoginLinkOpacity_WhenAnonymous()
    {
        await EnsureAnonymousHomeAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToBeVisibleAsync();

        var animationName = await loginLink.EvaluateAsync<string>(
            "element => getComputedStyle(element).animationName");
        animationName.ShouldStartWith("login-link-blink-pulse");

        var observedOpacities = new List<double>();
        for (var sample = 0; sample < 30; sample++)
        {
            observedOpacities.Add(await loginLink.EvaluateAsync<double>(
                "element => parseFloat(getComputedStyle(element).opacity)"));
            await Task.Delay(100);
        }

        observedOpacities.Min().ShouldBeLessThan(0.75);
        observedOpacities.Max().ShouldBeGreaterThan(0.9);
        observedOpacities.Min().ShouldBeGreaterThanOrEqualTo(0.5);
    }

    [Test]
    public async Task Should_HideBlinkId_WhenLoggedIn()
    {
        await LoginAsCurrentUser();

        await Expect(Page.Locator("#login-link-blink")).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(Logout.Elements.LogoutLink))).ToBeVisibleAsync();
    }

    [Test]
    public async Task Should_NavigateToLogin_WhenBlinkingLoginClicked()
    {
        await EnsureAnonymousHomeAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToHaveClassAsync(new Regex("login-link-blink"));

        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");
        await Expect(Page.GetByTestId(nameof(Login.Elements.User))).ToBeVisibleAsync();
    }

    [Test]
    public async Task Should_HideBlinkingLogin_WhenLoggedIn()
    {
        await LoginAsCurrentUser();

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
        await Expect(Page.Locator(".login-link-blink")).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(Logout.Elements.LogoutLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToBeVisibleAsync();
    }

    [Test]
    public async Task Should_RestoreBlinkingLogin_WhenLoggedOut()
    {
        await LoginAsCurrentUser();
        await Click(nameof(Logout.Elements.LogoutLink));
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();

        var loginLink = Page.GetByTestId(nameof(LoginLink.Elements.LoginLink));
        await Expect(loginLink).ToHaveClassAsync(new Regex("login-link-blink"));
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
    }

    [Test]
    [Category("Smoke")]
    public async Task LoginWithUsernameOnlyForwardsToHomePage()
    {
        await Page.GotoAsync("/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await TakeScreenshotAsync(1);

        var logoutLink = Page.GetByTestId(nameof(Logout.Elements.LogoutLink));
        if (await logoutLink.CountAsync() > 0)
        {
            await logoutLink.ClickAsync();
            await Page.WaitForURLAsync("**/");
        }

        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");
        await TakeScreenshotAsync(2);

        await Select(nameof(Login.Elements.User), "hsimpson");
        await TakeScreenshotAsync(3);

        await Click(nameof(Login.Elements.LoginButton));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await TakeScreenshotAsync(4);

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToHaveTextAsync("Welcome hsimpson!");
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Should_ShowLovejoyShortcut_OnLogin_WithoutSelectingMember()
    {
        await Page.GotoAsync("/login");

        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        await Expect(shortcut).ToBeVisibleAsync();
        await Expect(shortcut).ToHaveTextAsync("Log in as Timothy Lovejoy");
    }

    [Test]
    public async Task Should_LoginAsTlovejoy_WhenLovejoyShortcutClicked()
    {
        await Page.GotoAsync("/login");

        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        await ClickLovejoyShortcutUntilSignedInAsync(shortcut);

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.LogoutLink))).ToBeVisibleAsync();
    }

    [Test]
    public async Task Should_RetainWelcomeTlovejoy_WhenPageReloadedAfterLovejoyLogin()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Page.ReloadAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.LogoutLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(NavMenu.Elements.NewWorkOrder))).ToBeVisibleAsync();
    }

    [Test]
    public async Task Should_RetainWelcomeTlovejoy_WhenHardNavigatingHomeAfterLovejoyLogin()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.LogoutLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Should_RetainWelcomeTlovejoy_WhenHardNavigatingHomeAfterHealthcheck()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/_healthcheck");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome tlovejoy!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.LogoutLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Should_ShowLogin_WhenHardNavigatingHomeAfterLogout()
    {
        await LoginAsLovejoyViaShortcutAsync();

        await Click(nameof(Logout.Elements.LogoutLink));
        await Page.WaitForURLAsync("**/login");

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();
    }

    [Test]
    public async Task Should_ClearLocalStorage_AndShowLogin_ImmediatelyAfterLogout_BeforeHardNavigation()
    {
        await LoginAsLovejoyViaShortcutAsync();

        var logoutControl = Page.GetByTestId(nameof(Logout.Elements.LogoutLink));
        var tagName = await logoutControl.EvaluateAsync<string>("el => el.tagName.toLowerCase()");
        tagName.ShouldBe("button");
        await Expect(logoutControl).ToHaveAttributeAsync("type", "button");

        await Click(nameof(Logout.Elements.LogoutLink));
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();
    }

    [Test]
    public async Task Should_RemainAnonymous_WhenHardNavigatingHomeAfterHealthcheckAfterLogout()
    {
        await LoginAsLovejoyViaShortcutAsync();
        await Click(nameof(Logout.Elements.LogoutLink));
        await Page.WaitForURLAsync("**/login");
        (await GetPersistedUsernameAsync()).ShouldBeNull();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/_healthcheck");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);
        (await GetPersistedUsernameAsync()).ShouldBeNull();
    }

    [Test]
    public async Task Should_PersistGwillie_NotTlovejoy_WhenSwitchingUserAfterLogout()
    {
        await LoginAsLovejoyViaShortcutAsync();
        await Click(nameof(Logout.Elements.LogoutLink));
        await Page.WaitForURLAsync("**/login");
        (await GetPersistedUsernameAsync()).ShouldBeNull();

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText))).ToHaveCountAsync(0);

        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var willieOption = userSelect.Locator("option[value='gwillie']");
        await WaitForEmployeeOptionsRenderedAsync(willieOption);
        await Select(nameof(Login.Elements.User), "gwillie");
        await Click(nameof(Login.Elements.LoginButton));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome gwillie!");
        (await GetPersistedUsernameAsync()).ShouldBe("gwillie");

        await Page.GotoAsync(ServerFixture.ApplicationBaseUrl + "/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome gwillie!");
        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .Not.ToHaveTextAsync("Welcome tlovejoy!");
        (await GetPersistedUsernameAsync()).ShouldBe("gwillie");
    }

    [Test]
    public async Task Should_ShowHelperTextBelowMemberDropdown()
    {
        await Page.GotoAsync("/login");

        var userSelect = Page.GetByTestId(nameof(Login.Elements.User));
        var homerOption = userSelect.Locator("option[value='hsimpson']");
        await WaitForEmployeeOptionsRenderedAsync(homerOption);

        var helperText = Page.Locator("small.form-text.text-muted");
        await Expect(helperText).ToBeVisibleAsync();
        await Expect(helperText).ToHaveTextAsync("Not listed? Ask the church office to add you.");
    }

    private async Task LoginAsLovejoyViaShortcutAsync()
    {
        await Page.GotoAsync("/login");

        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        await ClickLovejoyShortcutUntilSignedInAsync(shortcut);

        await Expect(Page.GetByTestId(nameof(Logout.Elements.WelcomeText)))
            .ToHaveTextAsync("Welcome tlovejoy!");
    }

    private async Task SubmitLoginUntilSignedInAsync(ILocator userSelect, string userName, ILocator welcome)
    {
        // InteractiveAuto can replace the prerendered form and clear the selection before submit.
        for (var attempt = 0; attempt < 4 && !await welcome.IsVisibleAsync(); attempt++)
        {
            await Select(nameof(Login.Elements.User), userName);
            await Click(nameof(Login.Elements.LoginButton));
            try
            {
                await welcome.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 8_000
                });
            }
            catch (TimeoutException)
            {
                await Page.GotoAsync("/login");
                await WaitForEmployeeOptionsRenderedAsync(userSelect.Locator($"option[value='{userName}']"));
            }
        }
    }

    private async Task ClickLovejoyShortcutUntilSignedInAsync(ILocator shortcut)
    {
        var welcome = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        // The shortcut is in the prerendered HTML before the interactive click handler attaches.
        for (var attempt = 0; attempt < 6 && !await welcome.IsVisibleAsync(); attempt++)
        {
            await Click(nameof(Login.Elements.LovejoyShortcut));
            try
            {
                await welcome.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 5_000
                });
            }
            catch (TimeoutException)
            {
                await Page.GotoAsync("/login");
                await shortcut.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 90_000
                });
            }
        }
    }

    private async Task EnsureAnonymousHomeAsync()
    {
        await Page.GotoAsync("/");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var logoutLink = Page.GetByTestId(nameof(Logout.Elements.LogoutLink));
        if (await logoutLink.CountAsync() > 0)
        {
            await logoutLink.ClickAsync();
            await Page.WaitForURLAsync("**/");
        }

        await Expect(Page.GetByTestId(nameof(LoginLink.Elements.LoginLink))).ToBeVisibleAsync();
    }

    private async Task<string?> GetPersistedUsernameAsync() =>
        await Page.EvaluateAsync<string?>(
            "() => localStorage.getItem('bootcamp.userSession.username')");

    /// <summary>
    /// Regression (#9086): Lovejoy shortcut must await the in-flight EmployeeGetAllQuery
    /// so an early click still authenticates as tlovejoy once employees load.
    /// </summary>
    [Test]
    public async Task Should_LoginAsTlovejoy_WhenLovejoyClickedBeforeEmployeesLoaded()
    {
        const int employeeQueryDelayMs = 1_000;

        await Page.RouteAsync("**/*blazor-wasm-single-api*", async route =>
        {
            if (!string.Equals(route.Request.Method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                await route.ContinueAsync();
                return;
            }

            var postData = route.Request.PostData ?? string.Empty;
            if (postData.Contains("EmployeeGetAllQuery", StringComparison.Ordinal))
            {
                await Task.Delay(employeeQueryDelayMs);
            }

            await route.ContinueAsync();
        });

        await Page.GotoAsync("/login");
        var shortcut = Page.GetByTestId(nameof(Login.Elements.LovejoyShortcut));
        await shortcut.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 90_000
        });

        var employeeOptions = Page.GetByTestId(nameof(Login.Elements.User))
            .Locator("option[value]:not([value=''])");
        await Expect(employeeOptions).ToHaveCountAsync(0);

        await Click(nameof(Login.Elements.LovejoyShortcut));

        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToHaveTextAsync(
            "Welcome tlovejoy!",
            new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
    }
}
