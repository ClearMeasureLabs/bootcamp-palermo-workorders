using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>
/// Reopens a completed work order, moving it back to In Progress. Only the assignee
/// may execute it; executing clears <see cref="WorkOrder.CompletedDate"/> so the order
/// no longer looks completed.
/// </summary>
public record CompleteToInProgressCommand(WorkOrder WorkOrder, Employee CurrentUser) : StateCommandBase(WorkOrder,
CurrentUser)
{
    public const string Name = "Reopen";
    public override string TransitionVerbPresentTense => Name;

    public override string TransitionVerbPastTense => "Reopened";

    public override WorkOrderStatus GetBeginStatus()
    {
        return WorkOrderStatus.Complete;
    }

    protected override WorkOrderStatus GetEndStatus()
    {
        return WorkOrderStatus.InProgress;
    }

    protected override bool UserCanExecute(Employee currentUser)
    {
        return currentUser == WorkOrder.Assignee;
    }

    public override void Execute(StateCommandContext context)
    {
        WorkOrder.CompletedDate = null;
        base.Execute(context);
    }
}