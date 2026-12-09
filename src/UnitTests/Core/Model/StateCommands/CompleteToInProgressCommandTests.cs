using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.StateCommands;

[TestFixture]
public class CompleteToInProgressCommandTests : StateCommandBaseTests
{
    [Test]
    public void ShouldNotBeValidInWrongStatus()
    {
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Status = WorkOrderStatus.InProgress,
            Assignee = employee
        };

        var command = new CompleteToInProgressCommand(order, employee);
        Assert.That(command.IsValid(), Is.False);
    }

    [Test]
    public void ShouldNotBeValidWithWrongEmployee()
    {
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Status = WorkOrderStatus.Complete,
            Assignee = employee
        };

        var command = new CompleteToInProgressCommand(order, new Employee());
        Assert.That(command.IsValid(), Is.False);
    }

    [Test]
    public void ShouldBeValid()
    {
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Status = WorkOrderStatus.Complete,
            Assignee = employee
        };

        var command = new CompleteToInProgressCommand(order, employee);
        Assert.That(command.IsValid(), Is.True);
    }

    [Test]
    public void ShouldTransitionStateProperly()
    {
        var employee = new Employee();
        var order = new WorkOrder()
        {
            Number = "123",
            Status = WorkOrderStatus.Complete,
            Assignee = employee,
            CompletedDate = new DateTime(2026, 12, 9, 10, 30, 0, DateTimeKind.Utc)
        };

        var command = new CompleteToInProgressCommand(order, employee);
        command.Execute(new StateCommandContext());

        Assert.That(order.Status, Is.EqualTo(WorkOrderStatus.InProgress));
        Assert.That(order.CompletedDate, Is.Null);
    }

    [Test]
    public void ShouldUseReopenAsTransitionVerb()
    {
        var command = new CompleteToInProgressCommand(new WorkOrder(), new Employee());

        Assert.That(command.TransitionVerbPresentTense, Is.EqualTo(CompleteToInProgressCommand.Name));
        Assert.That(command.TransitionVerbPresentTense, Is.EqualTo("Reopen"));
        Assert.That(command.TransitionVerbPastTense, Is.EqualTo("Reopened"));
        Assert.That(command.Matches("Reopen"), Is.True);
    }

    [Test]
    public void ShouldBeginInCompleteStatusAndEndInProgress()
    {
        var command = new CompleteToInProgressCommand(new WorkOrder(), new Employee());

        Assert.That(command.GetBeginStatus(), Is.SameAs(WorkOrderStatus.Complete));
    }

    protected override StateCommandBase GetStateCommand(WorkOrder order, Employee employee)
    {
        return new CompleteToInProgressCommand(order, employee);
    }
}