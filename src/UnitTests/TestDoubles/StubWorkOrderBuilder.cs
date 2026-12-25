using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Shared stub work order builder for unit tests.
/// </summary>
public class StubWorkOrderBuilder(Guid? workOrderId = null, Employee? creator = null, string? title = null, string? description = null, string? instructions = null) : IWorkOrderBuilder
{
    public string? Number { get; set; } = "WO-TEST";

    public WorkOrder CreateNewWorkOrder(Employee currentUser)
    {
        return new WorkOrder
        {
            Id = workOrderId ?? Guid.NewGuid(),
            Number = Number ?? "WO-TEST",
            Status = WorkOrderStatus.Draft,
            Creator = creator ?? currentUser,
            Title = title ?? "Test Order",
            Description = description,
            Instructions = instructions
        };
    }
}

/// <summary>
/// Stub work order builder that creates work orders with empty title.
/// </summary>
public class StubWorkOrderBuilderEmptyTitle : IWorkOrderBuilder
{
    public WorkOrder CreateNewWorkOrder(Employee creator)
    {
        return new WorkOrder
        {
            Id = Guid.NewGuid(),
            Number = "WO-TEST",
            Status = WorkOrderStatus.Draft,
            Creator = creator,
            Title = ""
        };
    }
}