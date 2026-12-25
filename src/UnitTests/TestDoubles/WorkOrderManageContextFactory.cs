using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Toolbelt.Blazor.Extensions.DependencyInjection;
using StubUiBus = ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.StubUiBus;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Factory for creating standardized WorkOrderManage test contexts with common registrations.
/// </summary>
public class WorkOrderManageContextFactory
{
    public static BunitContext CreateNewModeContext(
        StubBus? bus = null,
        Employee? creator = null,
        Guid? workOrderId = null,
        string? title = null,
        string? description = null,
        string? instructions = null)
    {
        var ctx = new BunitContext();
        creator ??= new Employee("jpalermo", "Jeffrey", "Palermo", "jp@example.com") { Id = Guid.NewGuid() };
        workOrderId ??= Guid.NewGuid();

        ctx.Services.AddSingleton<IBus>((serviceProvider) => bus ?? new StubBus());
        ctx.Services.AddSingleton<IUiBus>((serviceProvider) => new StubUiBus());
        ctx.Services.AddSingleton(TimeProvider.System);
        ctx.Services.AddSingleton<IWorkOrderBuilder>(new StubWorkOrderBuilder(workOrderId, creator, title, description, instructions));
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(creator));
        ctx.Services.AddSingleton<ITranslationService>(new StubTranslationService());
        ctx.Services.AddSpeechSynthesis();
        ctx.Services.AddSpeechRecognition();

        var navigationManager = ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo(navigationManager.GetUriWithQueryParameter("Mode", "New"));

        return ctx;
    }

    public static BunitContext CreateEditModeContext(
        WorkOrder existingWorkOrder,
        Employee? currentUser = null,
        StubBus? bus = null)
    {
        var ctx = new BunitContext();
        currentUser ??= new Employee("jpalermo", "Jeffrey", "Palermo", "jp@example.com") { Id = Guid.NewGuid() };

        ctx.Services.AddSingleton<IBus>((serviceProvider) => bus ?? new StubBus(workOrderByNumber: existingWorkOrder));
        ctx.Services.AddSingleton<IUiBus>((serviceProvider) => new StubUiBus());
        ctx.Services.AddSingleton(TimeProvider.System);
        ctx.Services.AddSingleton<IWorkOrderBuilder>(new StubWorkOrderBuilder());
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(currentUser));
        ctx.Services.AddSingleton<ITranslationService>(new StubTranslationService());
        ctx.Services.AddSpeechSynthesis();
        ctx.Services.AddSpeechRecognition();

        var navigationManager = ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo(navigationManager.GetUriWithQueryParameter("Mode", "Edit"));

        return ctx;
    }
}