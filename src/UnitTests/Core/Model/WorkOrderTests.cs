using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderTests
{
    [Test]
    public void PropertiesShouldInitializeToProperDefaults()
    {
        var workOrder = new WorkOrder();
        workOrder.Id.ShouldBe(Guid.Empty);
        workOrder.Title.ShouldBe(string.Empty);
        workOrder.Description.ShouldBe(string.Empty);
        workOrder.Instructions.ShouldBe(string.Empty);
        workOrder.Status.ShouldBe(WorkOrderStatus.Draft);
        workOrder.Number.ShouldBeNull();
        workOrder.Creator.ShouldBeNull();
        workOrder.Assignee.ShouldBeNull();
        workOrder.DueDate.ShouldBeNull();
    }

    [Test]
    public void ToStringShouldReturnWoNumber()
    {
        var order = new WorkOrder() { Number = "456" };
        order.ToString().ShouldBe("Work Order 456");
    }

    [Test]
    public void PropertiesShouldGetAndSetValuesProperly()
    {
        var workOrder = new WorkOrder();
        var guid = Guid.NewGuid();
        var creator = new Employee();
        var assignee = new Employee();

        workOrder.Id = guid;
        workOrder.Title = "Title";
        workOrder.Description = "Description";
        workOrder.Instructions = "Bring ladder and safety gear";
        workOrder.Status = WorkOrderStatus.Complete;
        workOrder.Number = "Number";
        workOrder.Creator = creator;
        workOrder.Assignee = assignee;

        workOrder.Id.ShouldBe(guid);
        workOrder.Title.ShouldBe("Title");
        workOrder.Description.ShouldBe("Description");
        workOrder.Instructions.ShouldBe("Bring ladder and safety gear");
        workOrder.Status.ShouldBe(WorkOrderStatus.Complete);
        workOrder.Number.ShouldBe("Number");
        workOrder.Creator.ShouldBe(creator);
        workOrder.Assignee.ShouldBe(assignee);
    }

    [Test]
    public void ShouldShowFriendlyStatusValuesAsStrings()
    {
        var workOrder = new WorkOrder() { Status = WorkOrderStatus.Assigned };

        workOrder.FriendlyStatus.ShouldBe("Assigned");
    }

    [Test]
    public void ShouldTruncateTo4000CharactersOnDescription()
    {
        var longText = new string('x', WorkOrder.DescriptionMaxLength + 1);
        var order = new WorkOrder() { Description = longText };
        order.Description.Length.ShouldBe(WorkOrder.DescriptionMaxLength);
    }

    [Test]
    public void ShouldTruncateTo4000CharactersOnInstructions()
    {
        var longText = new string('x', WorkOrder.InstructionsMaxLength + 1);
        var order = new WorkOrder() { Instructions = longText };
        order.Instructions.Length.ShouldBe(WorkOrder.InstructionsMaxLength);
    }

    [Test]
    public void ShouldReturnEmptyStringWhenInstructionsSetToNull()
    {
        var order = new WorkOrder() { Instructions = null };
        order.Instructions.ShouldBe(string.Empty);
    }

    [Test]
    public void InstructionsMaxLength_ShouldBe4000()
    {
        WorkOrder.InstructionsMaxLength.ShouldBe(4000);
    }

    [Test]
    public void ShouldChangeStatus()
    {
        var order = new WorkOrder() { Status = WorkOrderStatus.Draft };
        order.ChangeStatus(WorkOrderStatus.Assigned);
        order.Status.ShouldBe(WorkOrderStatus.Assigned);
    }
}