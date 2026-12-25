using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using MediatR;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Shared stub bus for unit tests. Supports configurable work order responses.
/// </summary>
public class StubBus(WorkOrder[]? workOrderResults = null, WorkOrder? workOrderByNumber = null) : Bus(null!)
{
    public int SendCallCount { get; private set; }
    public WorkOrder[]? WorkOrderResults { get; set; } = workOrderResults;
    public WorkOrder? WorkOrderByNumber { get; set; } = workOrderByNumber;

    public override Task Publish(INotification notification)
    {
        return Task.CompletedTask;
    }

    public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
    {
        SendCallCount++;

        if (request is EmployeeGetAllQuery)
        {
            return Task.FromResult(EmployeeGetAllQueryResponse<TResponse>());
        }

        if (request is EmployeeByUserNameQuery)
        {
            return Task.FromResult(EmployeeByUserNameQueryResponse<TResponse>());
        }

        if (request is WorkOrderSpecificationQuery)
        {
            return Task.FromResult<TResponse>((TResponse)(object)(WorkOrderResults ?? WorkOrderSpecificationQueryResponse()));
        }

        if (request is WorkOrderAttachmentsQuery)
        {
            return Task.FromResult<TResponse>((TResponse)(object)Array.Empty<WorkOrderAttachment>());
        }

        if (request is WorkOrderByNumberQuery)
        {
            if (WorkOrderByNumber != null)
            {
                return Task.FromResult<TResponse>((TResponse)(object)WorkOrderByNumber);
            }

            var workOrder = new WorkOrder
            {
                Id = Guid.NewGuid(),
                Number = "WO-001",
                Title = "Fix broken door",
                Status = WorkOrderStatus.Draft,
                Creator = new Employee("jpalermo", "Jeffrey", "Palermo", "jeffrey@example.com")
            };
            return Task.FromResult<TResponse>((TResponse)(object)workOrder);
        }

        if (request is WorkOrderCountByStatusQuery)
        {
            var counts = WorkOrderStatus.GetAllItems().ToDictionary(s => s.Key, _ => 0);
            return Task.FromResult<TResponse>((TResponse)(object)counts);
        }

        throw new NotImplementedException($"Unhandled request type: {request.GetType().Name}");
    }

    private static Func<WorkOrder[]> WorkOrderSpecificationQueryResponse => () =>
    [
        new WorkOrder
        {
            Number = "WO-001",
            Title = "Fix broken door",
            Status = WorkOrderStatus.Draft,
            Creator = new Employee("jpalermo", "Jeffrey", "Palermo", "jeffrey@example.com"),
            Assignee = new Employee("hsimpson", "Homer", "Simpson", "homer@example.com")
        },
        new WorkOrder
        {
            Number = "WO-002",
            Title = "Replace light bulb",
            Status = WorkOrderStatus.Assigned,
            Creator = new Employee("mburns", "Montgomery", "Burns", "burns@example.com"),
            Assignee = new Employee("jpalermo", "Jeffrey", "Palermo", "jeffrey@example.com")
        }
    ];

    private static TResponse EmployeeByUserNameQueryResponse<TResponse>()
    {
        var employee = new Employee("hsimpson", "Homer", "Simpson", "homer@springfield.com");
        return (TResponse)(object)employee;
    }

    private TResponse EmployeeGetAllQueryResponse<TResponse>()
    {
        var employees = new[]
        {
            new Employee("hsimpson", "HOMER", "SIMPSON", "homer@springfield.com"),
            new Employee("mburns", "Montgomery", "Burns", "burns@plant.com"),
            new Employee("nflanders", "Ned", "Flanders", "ned@flanders.com"),
            new Employee("jdoe", "mary jane", "SIMPSON", "mj@test.com"),
            new Employee("tlovejoy", "Timothy", "Lovejoy Jr", "reverend@firstchurchspringfield.org")
        };
        return (TResponse)(object)employees;
    }
}

/// <summary>
/// Stub bus that captures the last assignee queried.
/// </summary>
public class StubBusWithAssigneeCapture : StubBus
{
    public string? LastAssigneeQueried { get; private set; }

    public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
    {
        if (request is EmployeeByUserNameQuery q)
        {
            LastAssigneeQueried = q.Username;
        }

        return base.Send(request);
    }
}

/// <summary>
/// Stub bus for WorkOrderManage tests with configurable work order by number and attachments.
/// </summary>
public class StubWorkOrderManageBus(WorkOrder? workOrderByNumber = null, WorkOrderAttachment[]? attachments = null) : Bus(null!)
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
            return Task.FromResult((TResponse)(object)(attachments ?? Array.Empty<WorkOrderAttachment>()));
        }

        if (request is WorkOrderByNumberQuery && workOrderByNumber != null)
        {
            return Task.FromResult((TResponse)(object)workOrderByNumber);
        }

        throw new NotImplementedException($"Unhandled request type: {request.GetType().Name}");
    }
}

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