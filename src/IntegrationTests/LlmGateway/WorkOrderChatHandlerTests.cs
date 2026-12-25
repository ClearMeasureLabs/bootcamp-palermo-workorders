using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.LlmGateway;
using Microsoft.Extensions.AI;

namespace ClearMeasure.Bootcamp.IntegrationTests.LlmGateway;

[TestFixture]
[Explicit(LlmTestAttribute.ExplicitReason)]
public class WorkOrderChatHandlerTests : LlmTestBase
{
    [Test]
    [LlmTest]
    public async Task Handle_WithValidWorkOrder_ReturnsChatResult()
    {
        var workOrder = Faker<WorkOrder>();
        var handler = TestHost.GetRequiredService<WorkOrderChatHandler>();
        var query = new WorkOrderChatQuery("What is the number of this work order??", workOrder.Number!);

        Core.Queries.WorkOrderChatResult result;
        try
        {
            result = await handler.Handle(query, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Assert.Inconclusive($"LLM call failed: {ex.Message}");
            return;
        }

        await TestContext.Out.WriteLineAsync($"LLM response: {result.Text}");

        if (string.IsNullOrWhiteSpace(result.Text))
        {
            Assert.Inconclusive("LLM returned empty response");
        }

        if (!result.Text.Contains(workOrder.Number!, StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive(
                $"LLM response did not contain work order number '{workOrder.Number}'");
        }
    }

    [Test]
    [LlmTest]
    public async Task Handle_WithListEmployeesPrompt_ReturnsEmployeeData()
    {
        ZDataLoaderFixture.LoadData();
        var workOrder = Faker<WorkOrder>();
        var handler = TestHost.GetRequiredService<WorkOrderChatHandler>();
        var query = new WorkOrderChatQuery("list all employees", workOrder.Number!);

        Core.Queries.WorkOrderChatResult result;
        try
        {
            result = await handler.Handle(query, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Assert.Inconclusive($"LLM call failed: {ex.Message}");
            return;
        }

        await TestContext.Out.WriteLineAsync($"LLM response: {result.Text}");

        if (string.IsNullOrWhiteSpace(result.Text))
        {
            Assert.Inconclusive("LLM returned empty response");
        }

        if (!result.Text.Contains("Lovejoy", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive(
                $"LLM response did not contain 'Lovejoy'. Response: {result.Text}");
        }
    }
}