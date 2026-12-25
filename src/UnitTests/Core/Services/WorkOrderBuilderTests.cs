using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Services;

[TestFixture]
public class WorkOrderBuilderTests
{
    [Test]
    public void ShouldCorrectlyBuildAWorkOrder()
    {
        var generator = new WorkOrderNumberGeneratorStub("124");

        var builder = new WorkOrderBuilder(generator);
        var creator = new Employee();
        var workOrder = builder.CreateNewWorkOrder(creator);

        workOrder.Creator.ShouldBe(creator);
        workOrder.Number.ShouldBe("124");
        workOrder.Assignee.ShouldBeNull();
        workOrder.Title.ShouldBeEmpty();
        workOrder.Description.ShouldBeEmpty();
        workOrder.Status.ShouldBe(WorkOrderStatus.Draft);
        workOrder.RoomNumber.ShouldBeNull();
    }
}

public class WorkOrderNumberGeneratorStub : IWorkOrderNumberGenerator
{
    private readonly string _numberToReturn;

    // ReSharper disable once ConvertToPrimaryConstructor -- epic guardrail: no mass primary-constructor conversion
    public WorkOrderNumberGeneratorStub(string numberToReturn)
    {
        _numberToReturn = numberToReturn;
    }

    public string GenerateNumber()
    {
        return _numberToReturn;
    }
}