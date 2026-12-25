using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ClientModel;

namespace ClearMeasure.Bootcamp.LlmGateway;

public class ApplicationChatHandler(ChatClientFactory factory, IToolProvider toolProvider, ILogger<ApplicationChatHandler> logger)
    : IRequestHandler<ApplicationChatQuery, ApplicationChatResult>
{
    internal const string FriendlyProviderErrorMessage =
        "I couldn't process that request. Please rephrase and try again.";

    public async Task<ApplicationChatResult> Handle(ApplicationChatQuery request, CancellationToken cancellationToken)
    {
        var tools = await toolProvider.GetToolsAsync();

        // LLM3: static system prompts travel via ChatOptions.Instructions instead of
        // inline system messages; only the logged-in-user context stays in the message list.
        var chatOptions = new ChatOptions
        {
            Tools = tools,
            Instructions = ApplicationChatPrompts.BuildInstructions()
        };
        var chatMessages = BuildChatMessages(request);

        IChatClient client = await factory.GetChatClient();
        try
        {
            ChatResponse response = await client.GetResponseAsync(chatMessages, chatOptions, cancellationToken);
            return ToResult(response);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or ClientResultException)
        {
            var statusCode = ex is ClientResultException cre ? cre.Status : (int?)null;
            logger.LogWarning(ex, "LLM provider refused or timed out: {StatusCode} {Reason}",
                statusCode, ex.Message);
            return new ApplicationChatResult(FriendlyProviderErrorMessage);
        }
    }

    /// <summary>
    /// Maps LLM <see cref="ChatResponse"/> to a remoting-safe DTO (Text only).
    /// </summary>
    internal static ApplicationChatResult ToResult(ChatResponse response)
    {
        var text = ExtractAssistantText(response);
        return new ApplicationChatResult(string.IsNullOrWhiteSpace(text) ? string.Empty : text);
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

    /// <summary>
    /// Builds the logged-in-user context, history, and user messages for an application
    /// chat turn. The static system prompts live in <see cref="ApplicationChatPrompts"/>
    /// and are passed via <see cref="ChatOptions.Instructions"/>.
    /// </summary>
    internal static List<ChatMessage> BuildChatMessages(ApplicationChatQuery request)
    {
        var chatMessages = new List<ChatMessage>
        {
            new(ChatRole.System, ApplicationChatPrompts.LoggedInUserPrompt(request.CurrentUsername)),
        };

        foreach (var history in request.ChatHistory)
        {
            var role = history.Role == "user" ? ChatRole.User : ChatRole.Assistant;
            chatMessages.Add(new ChatMessage(role, history.Content));
        }

        chatMessages.Add(new ChatMessage(ChatRole.User, request.Prompt));
        return chatMessages;
    }
}
