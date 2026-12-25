using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.IntegrationTests.DataAccess;
using ClearMeasure.Bootcamp.McpServer.Tools;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.McpServer;

[TestFixture]
public class McpCreateWorkOrderInstructionsTests
{
    [SetUp]
    public void Setup()
    {
        DatabaseCleaner.Clean(TestHost.GetRequiredService<DbContext>());
    }

    [Test]
    public async Task ShouldPersistExplicitInstructionsDistinctFromDescription()
    {
        await SeedCreatorAsync();
        var bus = TestHost.GetRequiredService<IBus>();
        var numberGenerator = new WorkOrderNumberGenerator();
        const string description = "Fix the broken window in the fellowship hall";
        const string instructions = "Bring ladder from east shed; do not block wheelchair ramp";

        var result = await WorkOrderTools.CreateWorkOrder(
            bus,
            numberGenerator,
            "New Work Order",
            description,
            "creator1",
            instructions: instructions);

        result.Title.ShouldBe("New Work Order");
        var number = result.Number;
        number.ShouldNotBeNullOrWhiteSpace();

        var reloaded = await bus.Send(new WorkOrderByNumberQuery(number));
        reloaded.ShouldNotBeNull();
        reloaded.Instructions.ShouldBe(instructions);
        reloaded.Instructions.ShouldNotBe(description);
        reloaded.Description.ShouldBe(description);
    }

    [Test]
    public async Task ShouldPersistEmptyInstructionsWhenOmitted()
    {
        await SeedCreatorAsync();
        var bus = TestHost.GetRequiredService<IBus>();
        var numberGenerator = new WorkOrderNumberGenerator();

        var result = await WorkOrderTools.CreateWorkOrder(
            bus,
            numberGenerator,
            "Omitted instructions",
            "Description only",
            "creator1");

        var number = result.Number;
        var reloaded = await bus.Send(new WorkOrderByNumberQuery(number!));
        reloaded!.Instructions.ShouldBe(string.Empty);
    }

    [Test]
    public async Task ShouldPersistEmptyInstructionsWhenEmpty()
    {
        await SeedCreatorAsync();
        var bus = TestHost.GetRequiredService<IBus>();
        var numberGenerator = new WorkOrderNumberGenerator();

        var result = await WorkOrderTools.CreateWorkOrder(
            bus,
            numberGenerator,
            "Empty instructions",
            "Description only",
            "creator1",
            instructions: string.Empty);

        var number = result.Number;
        var reloaded = await bus.Send(new WorkOrderByNumberQuery(number!));
        reloaded!.Instructions.ShouldBe(string.Empty);
    }

    [Test]
    public async Task ShouldTruncateInstructionsTo4000CharactersOnCreate()
    {
        await SeedCreatorAsync();
        var bus = TestHost.GetRequiredService<IBus>();
        var numberGenerator = new WorkOrderNumberGenerator();
        var longInstructions = new string('I', WorkOrder.InstructionsMaxLength + 1);
        var expected = new string('I', WorkOrder.InstructionsMaxLength);

        var result = await WorkOrderTools.CreateWorkOrder(
            bus,
            numberGenerator,
            "Long instructions",
            "Description",
            "creator1",
            instructions: longInstructions);

        result.Title.ShouldBe("Long instructions");
        var number = result.Number;
        var reloaded = await bus.Send(new WorkOrderByNumberQuery(number!));
        reloaded!.Instructions!.Length.ShouldBe(WorkOrder.InstructionsMaxLength);
        reloaded.Instructions.ShouldBe(expected);
    }

    [Test]
    public async Task ShouldReturnNotFoundWhenCreatorMissing()
    {
        var bus = TestHost.GetRequiredService<IBus>();
        var numberGenerator = new WorkOrderNumberGenerator();

        var exception = await Should.ThrowAsync<McpException>(() => WorkOrderTools.CreateWorkOrder(
            bus,
            numberGenerator,
            "Title",
            "Description",
            "nonexistent_user",
            instructions: "Some instructions"));

        exception.Message.ShouldBe("Employee with username 'nonexistent_user' not found.");
    }

    private static async Task SeedCreatorAsync()
    {
        var employee = new Employee("creator1", "Jane", "Smith", "jane@test.com");
        await using var context = TestHost.GetRequiredService<Microsoft.EntityFrameworkCore.DbContext>();
        context.Add(employee);
        await context.SaveChangesAsync();
    }
}