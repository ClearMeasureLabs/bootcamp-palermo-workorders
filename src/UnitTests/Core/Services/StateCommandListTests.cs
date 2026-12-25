using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Services;

[TestFixture]
public class StateCommandListTests
{
    [Test]
    public void ShouldGetNoValidStateCommandsForWrongUser()
    {
        var facilitator = new StateCommandList();
        var workOrder = new WorkOrder();
        var employee = new Employee();
        var commands = facilitator.GetValidStateCommands(workOrder, employee);

        commands.Length.ShouldBe(0);
    }

    [Test]
    public void ShouldReturnAllStateCommandsInCorrectOrder()
    {
        var facilitator = new StateCommandList();
        var commands = facilitator.GetAllStateCommands(new WorkOrder(), new Employee());

        commands.Length.ShouldBe(6);

        commands[0].ShouldBeOfType<SaveDraftCommand>();
        commands[1].ShouldBeOfType<DraftToAssignedCommand>();
        commands[2].ShouldBeOfType<AssignedToInProgressCommand>();
        commands[3].ShouldBeOfType<InProgressToAssignedCommand>();
        commands[4].ShouldBeOfType<InProgressToCompleteCommand>();
        commands[5].ShouldBeOfType<AssignedToCancelledCommand>();
    }

    [Test]
    public void ShouldFilterFullListToReturnValidCommands()
    {
        var stubFacilitator = new StubStateCommandList();
        var commandsToReturn = new IStateCommand[]
        {
            new StubbedStateCommand(true),
            new StubbedStateCommand(true),
            new StubbedStateCommand(false)
        };

        stubFacilitator.CommandsToReturn = commandsToReturn;

        var commands = stubFacilitator.GetValidStateCommands(null!, null!);

        Assert.That(commands.Length, Is.EqualTo(2));
    }

    [Test]
    public void ShouldGetValidMatchingCommands()
    {
        var workOrder = new WorkOrder();
        var employee = new Employee();
        workOrder.Creator = employee;
        var stubFacilitator = new StubStateCommandList();
        var expected = new StubbedStateCommand(true)
        {
            TransitionVerbPresentTense = "Save",
        };

        var commandsToReturn = new IStateCommand[]
        {
            expected,
            new StubbedStateCommand(true),
            new StubbedStateCommand(false)
        };

        stubFacilitator.CommandsToReturn = commandsToReturn;

        var commands = stubFacilitator.GetMatchingCommand(workOrder, employee, "Save");

        Assert.That(commands, Is.SameAs(expected));
        }

    private class StubStateCommandList : StateCommandList
    {
        public IStateCommand[] CommandsToReturn { get; set; } = null!;

        public override IStateCommand[] GetAllStateCommands(WorkOrder workOrder, Employee employee)
        {
            return CommandsToReturn;
        }
    }

    private class StubbedStateCommand(bool isValid) : IStateCommand
    {
        public bool IsValid()
        {
            return isValid;
        }

        public string TransitionVerbPresentTense { get; init; } = String.Empty;

        public bool Matches(string commandName)
        {
            return TransitionVerbPresentTense == commandName;
		}

        public WorkOrderStatus GetBeginStatus()
        {
            throw new NotImplementedException();
        }

        public void Execute(StateCommandContext context)
        {
            throw new NotImplementedException();
        }
    }
}