using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using MediatR;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Stub bus that captures state commands for WorkOrderManage Submit tests.
/// </summary>
public class StubSubmitBus(WorkOrder? existing = null) : Bus(null!)
{
    public object? LastCommand { get; private set; }
    public int WorkOrderByNumberHits { get; private set; }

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
            WorkOrderByNumberHits++;
            return Task.FromResult((TResponse)(object)(existing ?? throw new InvalidOperationException("missing")));
        }

        if (request is EmployeeByUserNameQuery byUser)
        {
            var employee = new Employee(byUser.Username, "A", "B", "a@b.com");
            return Task.FromResult((TResponse)(object)employee);
        }

        if (request is IStateCommand)
        {
            LastCommand = request;
            var wo = existing ?? new WorkOrder { Number = "WO-TEST", Status = WorkOrderStatus.Draft };
            var result = new StateCommandResult(wo);
            return Task.FromResult((TResponse)(object)result);
        }

        throw new NotImplementedException(request.GetType().Name);
    }
}