using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using System.Collections.Concurrent;
using Login = ClearMeasure.Bootcamp.UI.Shared.Pages.Login;

// ReSharper disable MethodHasAsyncOverload -- Qodana C6 (#9039): Playwright/NUnit sync APIs are the
// idiomatic call shape here; qodana.yaml path-scoped exclude is documentation-only (qodana-cdnet
// ignores it, see #8986/C2), so enforcement is this file-level directive.
namespace ClearMeasure.Bootcamp.AcceptanceTests;

/// <summary>
/// Per-test state container for parallel test execution.
/// Each test gets its own isolated state including browser page, user, and test tag.
/// </summary>
public class TestState
{
    public required IPage Page { get; init; }
    public required IBrowserContext BrowserContext { get; init; }
    public Employee CurrentUser { get; init; } = null!;
    public required string TestTag { get; init; }
}

/// <summary>
/// Base class for acceptance tests supporting parallel execution with ParallelScope.Children.
/// Each test gets its own isolated BrowserContext (from the single shared browser launched by
/// ServerFixture), page, user, and test tag. Browser contexts are isolated (separate
/// cookies/storage) and cheap to create, so the suite launches one Chromium instead of one
/// per test. Does not inherit from PageTest to avoid thread-safety issues with Playwright's
/// internal collections.
/// </summary>
public abstract class AcceptanceTestBase
{
    private static readonly ConcurrentDictionary<string, TestState> TestStates = new();

    /// <summary>
    /// Consistent timeout budget for element interaction waits in the Click/Input/Select helpers.
    /// Matches the 30s expect-timeout budget set in ServerFixture.OneTimeSetUp; Playwright's
    /// auto-retrying waits replace the former triple-poll visibility hacks that masked races.
    /// </summary>
    private const int ElementTimeoutMs = 30_000;

    /// <summary>
    /// Fixed browser locale for all Playwright contexts so date/number formatting in the UI
    /// is deterministic regardless of the host machine's culture.
    /// </summary>
    public const string BrowserLocale = "en-US";

    private bool SkipScreenshotsForSpeed { get; } = ServerFixture.SkipScreenshotsForSpeed;
    protected IBus Bus => TestHost.GetRequiredService<IBus>();

    protected static async Task SkipIfNoChatClient()
    {
        var factory = TestHost.GetRequiredService<ChatClientFactory>();
        var availability = await factory.IsChatClientAvailable();

        if (!availability.IsAvailable)
        {
            Assert.Ignore(availability.Message);
        }
    }

    private string TestId => TestContext.CurrentContext.Test.ID;
    
    /// <summary>
    /// Gets the current test's state container.
    /// </summary>
    private TestState State => TestStates[TestId];
    
    /// <summary>
    /// Gets the browser page for the current test.
    /// </summary>
    protected IPage Page => State.Page;
    
    /// <summary>
    /// Gets the current user for the current test.
    /// </summary>
    protected Employee CurrentUser => State.CurrentUser;
    
    /// <summary>
    /// Unique tag for this test instance to isolate test data in parallel execution.
    /// </summary>
    protected string TestTag => State.TestTag;

    protected virtual bool RequiresBrowser => true;

    [SetUp]
    public async Task SetUpAsync()
    {
        if (!RequiresBrowser) return;

        var testTag = Guid.NewGuid().ToString("N")[..8];
        var currentUser = CreateTestUser(testTag);

        // Per-test isolation comes from a fresh BrowserContext on the shared browser —
        // contexts have separate cookies/storage and are cheap to create, so no per-test
        // browser launch (and no randomized --window-position) is needed.
        var browserContext = await ServerFixture.SharedBrowser!.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = ServerFixture.ApplicationBaseUrl,
            IgnoreHTTPSErrors = true,
            Locale = BrowserLocale,
            ViewportSize = new ViewportSize { Width = 800, Height = 600 }
        });
        browserContext.SetDefaultTimeout(60_000);

        await browserContext.Tracing.StartAsync(new TracingStartOptions
        {
            Title = $"{TestContext.CurrentContext.Test.ClassName}.{TestContext.CurrentContext.Test.Name}",
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });

        var page = await browserContext.NewPageAsync().ConfigureAwait(false);

        var state = new TestState
        {
            Page = page,
            BrowserContext = browserContext,
            CurrentUser = currentUser,
            TestTag = testTag
        };

        TestStates[TestId] = state;

        const int maxRetries = 3;
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await page.GotoAsync("/");
                await page.WaitForURLAsync("/");
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                break;
            }
            catch (PlaywrightException) when (attempt < maxRetries)
            {
                await Task.Delay(2000);
            }
        }
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        if (!TestStates.TryRemove(TestId, out var state))
            return;

        await SafeStopTracingAsync(state);
        await SafeCloseAsync(() => state.Page.CloseAsync(), "Page");
        await SafeCloseAsync(() => state.BrowserContext.CloseAsync(), "BrowserContext");
        // The shared browser is owned by ServerFixture and closed in OneTimeTearDown.
    }

    private async Task SafeStopTracingAsync(TestState state)
    {
        try
        {
            await state.BrowserContext.Tracing.StopAsync(new TracingStopOptions
            {
                Path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "playwright-traces",
                    $"{TestContext.CurrentContext.Test.ClassName}.{TestContext.CurrentContext.Test.Name}.zip")
            });
        }
        catch (Exception ex)
        {
            TestContext.Out.WriteLine($"TearDownAsync: ignoring tracing stop failure for {TestId}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private async Task SafeCloseAsync(Func<Task> closeAsync, string resourceName)
    {
        try
        {
            await closeAsync();
        }
        catch (Exception ex)
        {
            TestContext.Out.WriteLine($"TearDownAsync: ignoring failure closing {resourceName} for {TestId}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// Playwright assertion helper - wraps Assertions.Expect for the current page context.
    /// </summary>
    protected ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);
    
    /// <summary>
    /// Playwright assertion helper - wraps Assertions.Expect for the current page.
    /// </summary>
    protected IPageAssertions Expect(IPage page) => Assertions.Expect(page);

    protected async Task TakeScreenshotAsync(int stepNumber=0, string? stepName = null)
    {
        if (SkipScreenshotsForSpeed) return;

        var test = TestContext.CurrentContext.Test;
        var testName = test.ClassName + "-" + test.Name;
        var fileName = $"{testName}-{stepNumber}{stepName}{Guid.NewGuid()}.png";
        await Page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = fileName
        });
        TestContext.AddTestAttachment(Path.GetFullPath(fileName));
    }

    protected TK Faker<TK>()
    {
        return TestHost.Faker<TK>();
    }

    /// <summary>
    /// Creates a unique test user for this test instance to enable parallel test execution.
    /// </summary>
    private static Employee CreateTestUser(string testTag)
    {
        using var context = TestHost.NewDbContext();
        var employee = TestHost.Faker<Employee>();
        employee.UserName = $"test_{testTag}_{employee.UserName}";
        employee.AddRole(new Role("admin", true, true));
        context.Add(employee);
        context.SaveChanges();
        return employee;
    }

    protected async Task LoginAsCurrentUser()
    {
        var username = CurrentUser.UserName;
        await TakeScreenshotAsync();
        await Click(nameof(LoginLink.Elements.LoginLink));
        await Page.WaitForURLAsync("**/login");
        await Expect(Page.GetByTestId(nameof(Login.Elements.User))).ToBeVisibleAsync();

        // Fill in username only
        await Select(nameof(Login.Elements.User), username);

        // Submit form
        await TakeScreenshotAsync();
        await Click(nameof(Login.Elements.LoginButton));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await TakeScreenshotAsync();
        // Assert: Should be redirected to home and see welcome message
        var welcomeTextLocator = Page.GetByTestId(nameof(Logout.Elements.WelcomeText));
        await Expect(welcomeTextLocator).ToContainTextAsync($"Welcome {CurrentUser.UserName}");
        await welcomeTextLocator.DblClickAsync(); // causes the browser to finish DOM loading - HACK
    }

    /// <summary>
    /// Clicks an element by data-testid. Waits once for visibility with the consistent
    /// <see cref="ElementTimeoutMs"/> budget (Playwright's auto-retrying wait replaces the former
    /// triple-poll hack), then triggers the click via EvaluateAsync so Playwright does not wait for
    /// a full page navigation; Blazor WASM uses client-side routing, so navigation never "finishes"
    /// in the classic sense and would cause a 60s timeout. Callers that need to wait for a new view
    /// should use WaitForURLAsync or similar after Click.
    /// </summary>
    protected async Task Click(string elementTestId)
    {
        await TakeScreenshotAsync();
        var locator = Page.GetByTestId(elementTestId);
        await locator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = ElementTimeoutMs
        });
        await WaitForInteractiveAsync();
        await locator.FocusAsync();
        await locator.BlurAsync();
        await locator.EvaluateAsync("el => el.click()");
    }

    /// <summary>
    /// Waits until the layout reports that the InteractiveAuto circuit is running.
    /// Static prerender shows the same controls before Blazor attaches handlers.
    /// </summary>
    private async Task WaitForInteractiveAsync()
    {
        await Page.Locator("[data-interactive='true']").WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Attached,
            Timeout = ElementTimeoutMs
        });
    }

    /// <summary>
    /// Waits until the New Work Order form is bound (WorkOrderNumber visible).
    /// Call before filling Title/Description/Instructions on mode=New; URL alone is not ready.
    /// </summary>
    protected async Task WaitForNewWorkOrderFormReadyAsync()
    {
        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await Expect(woNumberLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = ElementTimeoutMs });
    }

    protected async Task Input(string elementTestId, string? value)
    {
        var locator = Page.GetByTestId(elementTestId);
        await locator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = ElementTimeoutMs
        });
        await Expect(locator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = ElementTimeoutMs });

        // Under parallel load, the Blazor WASM page may render with disabled fields before the
        // server responds with state commands. ToBeEditableAsync auto-retries within the
        // consistent timeout budget; only if the field never becomes editable do we reload once
        // (stale circuit fallback) and wait again with the same budget.
        try
        {
            await Expect(locator).ToBeEditableAsync(new LocatorAssertionsToBeEditableOptions { Timeout = ElementTimeoutMs });
        }
        catch (PlaywrightException)
        {
            await Page.ReloadAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Expect(locator).ToBeEditableAsync(new LocatorAssertionsToBeEditableOptions { Timeout = ElementTimeoutMs });
        }

        await WaitForInteractiveAsync();
        await locator.ClearAsync();
        await locator.FillAsync(value ?? "");
        await locator.BlurAsync();

        await Expect(locator).ToHaveValueAsync(value ?? "", new LocatorAssertionsToHaveValueOptions { Timeout = ElementTimeoutMs });
    }

    protected async Task Select(string elementTestId, string? value)
    {
        var locator = Page.GetByTestId(elementTestId);
        await locator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = ElementTimeoutMs
        });
        await Expect(locator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = ElementTimeoutMs });

        // Same disabled-field race as Input: wait with the consistent budget, reload once only
        // if the control never becomes editable.
        try
        {
            await Expect(locator).ToBeEditableAsync(new LocatorAssertionsToBeEditableOptions { Timeout = ElementTimeoutMs });
        }
        catch (PlaywrightException)
        {
            await Page.ReloadAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Expect(locator).ToBeEditableAsync(new LocatorAssertionsToBeEditableOptions { Timeout = ElementTimeoutMs });
        }

        await WaitForInteractiveAsync();
        if (!string.IsNullOrEmpty(value))
        {
            await locator.Locator($"option[value='{value}']").WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Attached,
                Timeout = ElementTimeoutMs
            });
        }

        await locator.SelectOptionAsync(value ?? "");
    }

    protected async Task<WorkOrder> CreateAndSaveNewWorkOrder()
    {
        var order = Faker<WorkOrder>();
        order.Title = $"[{TestTag}] from automation";
        order.Number = null;
        var testTitle = order.Title;
        var testDescription = order.Description;
        var testInstructions = order.Instructions;
        var testRoomNumber = order.RoomNumber;

        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Click(nameof(NavMenu.Elements.NewWorkOrder));
        await Page.WaitForURLAsync("**/workorder/manage?mode=New");
        await TakeScreenshotAsync(1, "NewWorkOrderPage");

        await WaitForNewWorkOrderFormReadyAsync();
        ILocator woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        var newWorkOrderNumber = await woNumberLocator.InnerTextAsync();
        order.Number = newWorkOrderNumber;
        await Input(nameof(WorkOrderManage.Elements.Title), testTitle);
        await Input(nameof(WorkOrderManage.Elements.Description), testDescription);
        if (!string.IsNullOrEmpty(testInstructions))
        {
            await Input(nameof(WorkOrderManage.Elements.Instructions), testInstructions);
        }
        await Input(nameof(WorkOrderManage.Elements.RoomNumber), testRoomNumber);
        await TakeScreenshotAsync(2, "FormFilled");

        var saveButtonTestId = nameof(WorkOrderManage.Elements.CommandButton) + SaveDraftCommand.Name;
        await Click(saveButtonTestId);
        await Page.WaitForURLAsync("**/workorder/search", new PageWaitForURLOptions { Timeout = 90_000 });
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var rehyratedOrder = await PollingHelper.PollUntilAsync(async () =>
            await Bus.Send(new WorkOrderByNumberQuery(order.Number)),
            maxAttempts: 10, initialDelayMs: 1000);
        rehyratedOrder.ShouldNotBeNull();

        return rehyratedOrder;
    }

    protected async Task<WorkOrder> ClickWorkOrderNumberFromSearchPage(WorkOrder order)
    {
        // Status commands NavigateTo /workorder/search; wait for that URL and row link
        // before click so Blazor result render races do not time out on WorkOrderLink*.
        if (!Page.Url.Contains("/workorder/search", StringComparison.OrdinalIgnoreCase))
        {
            await Page.WaitForURLAsync("**/workorder/search", new PageWaitForURLOptions { Timeout = 90_000 });
        }

        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var linkTestId = nameof(WorkOrderSearch.Elements.WorkOrderLink) + order.Number;
        await Page.GetByTestId(linkTestId).WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 60_000
        });
        await Click(linkTestId);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await woNumberLocator.WaitForAsync();
        await Expect(woNumberLocator).ToHaveTextAsync(order.Number!);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return order;
    }

    protected async Task<WorkOrder> AssignExistingWorkOrder(WorkOrder order, string username)
    {
        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await woNumberLocator.WaitForAsync();
        await Expect(woNumberLocator).ToHaveTextAsync(order.Number!);
        
        await Select(nameof(WorkOrderManage.Elements.Assignee), username);
        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Title))).ToHaveValueAsync(order.Title ?? "");
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Description))).ToHaveValueAsync(order.Description ?? "");
        await Click(nameof(WorkOrderManage.Elements.CommandButton) + DraftToAssignedCommand.Name);

        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        WorkOrder rehyratedOrder = await Bus.Send(new WorkOrderByNumberQuery(order.Number!)) ?? throw new InvalidOperationException();

        return rehyratedOrder;
    }

    protected async Task<WorkOrder> BeginExistingWorkOrder(WorkOrder order)
    {
        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await woNumberLocator.WaitForAsync();
        await Expect(woNumberLocator).ToHaveTextAsync(order.Number!);

        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description);
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Title))).ToHaveValueAsync(order.Title ?? "");
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Description))).ToHaveValueAsync(order.Description ?? "");
        await Click(nameof(WorkOrderManage.Elements.CommandButton) + AssignedToInProgressCommand.Name);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        WorkOrder rehyratedOrder = await Bus.Send(new WorkOrderByNumberQuery(order.Number!)) ?? throw new InvalidOperationException();

        return rehyratedOrder;
    }

    protected async Task<WorkOrder> CompleteExistingWorkOrder(WorkOrder order)
    {
        var woNumberLocator = Page.GetByTestId(nameof(WorkOrderManage.Elements.WorkOrderNumber));
        await woNumberLocator.WaitForAsync();
        await Expect(woNumberLocator).ToHaveTextAsync(order.Number!);

        await Input(nameof(WorkOrderManage.Elements.Title), order.Title);
        await Input(nameof(WorkOrderManage.Elements.Description), order.Description);
        if (!string.IsNullOrEmpty(order.Instructions))
        {
            await Input(nameof(WorkOrderManage.Elements.Instructions), order.Instructions);
        }
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Title))).ToHaveValueAsync(order.Title ?? "");
        await Expect(Page.GetByTestId(nameof(WorkOrderManage.Elements.Description))).ToHaveValueAsync(order.Description ?? "");
        await Click(nameof(WorkOrderManage.Elements.CommandButton) + InProgressToCompleteCommand.Name);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        WorkOrder rehyratedOrder = await Bus.Send(new WorkOrderByNumberQuery(order.Number!)) ?? throw new InvalidOperationException();
        return rehyratedOrder;
    }
}