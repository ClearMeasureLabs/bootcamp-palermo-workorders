using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

internal static class WorkOrderQueryFilters
{
    public static IQueryable<WorkOrder> Apply(
        IQueryable<WorkOrder> query,
        Employee? assignee,
        Employee? creator,
        WorkOrderStatus? status,
        bool overdueOnly = false,
        TimeProvider? timeProvider = null)
    {
        if (assignee != null)
        {
            query = query.Where(wo => wo.Assignee == assignee);
        }

        if (creator != null)
        {
            query = query.Where(wo => wo.Creator == creator);
        }

        if (status != null)
        {
            query = query.Where(wo => wo.Status == status);
        }

        if (overdueOnly)
        {
            query = ApplyOverdueFilter(query, timeProvider);
        }

        return query;
    }

    private static IQueryable<WorkOrder> ApplyOverdueFilter(IQueryable<WorkOrder> query, TimeProvider? timeProvider)
    {
        var clock = timeProvider ?? TimeProvider.System;
        var today = DateOnly.FromDateTime(clock.GetUtcNow().DateTime.Date);
        var draft = WorkOrderStatus.Draft;
        var assigned = WorkOrderStatus.Assigned;
        var inProgress = WorkOrderStatus.InProgress;
        return query.Where(wo =>
            wo.DueDate < today &&
            (wo.Status == draft || wo.Status == assigned || wo.Status == inProgress));
    }

    public static IQueryable<WorkOrder> Apply(
        IQueryable<WorkOrder> query,
        WorkOrderSearchSpecification specification,
        TimeProvider? timeProvider = null) =>
        Apply(query, specification.Assignee, specification.Creator, specification.Status, timeProvider: timeProvider);

    public static IQueryable<WorkOrder> Apply(
        IQueryable<WorkOrder> query,
        WorkOrderSpecificationQuery specification,
        TimeProvider? timeProvider = null) =>
        Apply(query, specification.Assignee, specification.Creator, specification.Status,
            specification.OverdueOnly, timeProvider);
}
