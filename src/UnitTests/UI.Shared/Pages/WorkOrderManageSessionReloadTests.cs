using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

[TestFixture]
public class WorkOrderManageSessionReloadTests
{
    [Test]
    public async Task ShouldLoadWorkOrderNumber_WhenSessionBecomesAvailableAfterFirstRender()
    {
        await using var ctx = new BunitContext();
        var creator = new Employee("jpalermo", "Jeffrey", "Palermo", "jp@example.com") { Id = Guid.NewGuid() };
        var workOrder = new WorkOrder
        {
            Id = Guid.NewGuid(),
            Number = "WO42",
            Title = "Reload",
            Status = WorkOrderStatus.Draft,
            Creator = creator
        };
        var session = new DelayedUserSession(creator);

        ctx.Services.AddSingleton<IBus>(new StubReloadBus(workOrder));
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(TimeProvider.System);
        ctx.Services.AddSingleton<IWorkOrderBuilder>(new StubWorkOrderBuilder(workOrder.Id, creator));
        ctx.Services.AddSingleton<IUserSession>(session);
        ctx.Services.AddSingleton<ITranslationService>(new StubTranslationService());
        ctx.Services.AddSpeechSynthesis();
        ctx.Services.AddSpeechRecognition();

        var navigationManager = ctx.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo("/workorder/manage/WO42?mode=Edit");

        var component = ctx.Render<WorkOrderManage>(parameters => parameters.Add(p => p.Id, "WO42"));
        await component.WaitForAssertionAsync(
            () => component.Find($"[data-testid='{WorkOrderManage.Elements.WorkOrderNumber}']")
                .TextContent.Trim().ShouldBe("WO42"),
            TimeSpan.FromSeconds(5));
        session.Calls.ShouldBeGreaterThan(1);
    }

    private sealed class DelayedUserSession(Employee employee) : IUserSession
    {
        public int Calls { get; private set; }

        public Task<Employee?> GetCurrentUserAsync()
        {
            Calls++;
            if (Calls == 1)
            {
                throw new InvalidOperationException("session is not ready");
            }

            return Task.FromResult(Calls == 2 ? null : employee);
        }
    }

    private sealed class StubReloadBus(WorkOrder workOrder) : Bus(null!)
    {
        public override Task Publish(INotification notification) => Task.CompletedTask;

        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is EmployeeGetAllQuery)
            {
                return Task.FromResult((TResponse)(object)Array.Empty<Employee>());
            }

            if (request is WorkOrderAttachmentsQuery)
            {
                return Task.FromResult((TResponse)(object)Array.Empty<WorkOrderAttachment>());
            }

            if (request is WorkOrderByNumberQuery)
            {
                return Task.FromResult((TResponse)(object)workOrder);
            }

            if (request is EmployeeByUserNameQuery)
            {
                return Task.FromResult((TResponse)(object)workOrder.Creator!);
            }

            throw new NotImplementedException(request.GetType().Name);
        }
    }
}
