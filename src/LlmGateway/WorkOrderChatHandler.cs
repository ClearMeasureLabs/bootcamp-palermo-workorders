using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ClientModel;

namespace ClearMeasure.Bootcamp.LlmGateway;

public class WorkOrderChatHandler(ChatClientFactory factory, WorkOrderTool workOrderTool, ILogger<WorkOrderChatHandler> logger) : IRequestHandler<WorkOrderChatQuery, WorkOrderChatResult>
{
    internal const string FriendlyProviderErrorMessage =
        "I couldn't process that request. Please rephrase and try again.";

    private readonly ChatOptions _chatOptions = new()
    {
        Tools = [
            AIFunctionFactory.Create(workOrderTool.GetWorkOrderByNumber),
            AIFunctionFactory.Create(workOrderTool.GetAllEmployees)
        ]
    };

    public async Task<WorkOrderChatResult> Handle(WorkOrderChatQuery request, CancellationToken cancellationToken)
    {
        string prompt = request.Prompt;
        var chatMessages = new List<ChatMessage>()
        {
            new(ChatRole.System, "You help user's do the work specified in the WorkOrder"),
            new(ChatRole.System, $"Work Order number is {request.WorkOrderNumber}"),
            new(ChatRole.System, "Limit answer to 3 sentences unless listing data. When listing items, include ALL items from the tool response. Be brief otherwise."),
            new(ChatRole.User, prompt)
        };

        IChatClient client = await factory.GetChatClient();
        try
        {
            ChatResponse response = await client.GetResponseAsync(chatMessages, _chatOptions, cancellationToken);
            return ToResult(response);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or ClientResultException)
        {
            var statusCode = ex is ClientResultException cre ? cre.Status : (int?)null;
            logger.LogWarning(ex, "LLM provider refused or timed out: {StatusCode} {Reason}",
                statusCode, ex.Message);
            return new WorkOrderChatResult(FriendlyProviderErrorMessage);
        }
    }

    /// <summary>
    /// Maps LLM <see cref="ChatResponse"/> to a remoting-safe DTO (Text only).
    /// </summary>
    internal static WorkOrderChatResult ToResult(ChatResponse response)
    {
        var text = ExtractAssistantText(response);
        return new WorkOrderChatResult(string.IsNullOrWhiteSpace(text) ? string.Empty : text);
    }

    /// <summary>
    /// Prefers <see cref="ChatResponse.Text"/>; falls back to last assistant message text
    /// when tool-invocation responses leave Text empty.
    /// </summary>
    private static string ExtractAssistantText(ChatResponse response)
    {
        if (!string.IsNullOrWhiteSpace(response.Text))
        {
            return response.Text;
        }

        return response.Messages
            .LastOrDefault(m => m.Role == ChatRole.Assistant)
            ?.Text
            ?? string.Empty;
    }
}