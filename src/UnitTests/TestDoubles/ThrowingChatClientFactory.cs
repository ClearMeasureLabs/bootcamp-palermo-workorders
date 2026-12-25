using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Chat client factory that returns a chat client whose GetChatClient call throws the given exception.
/// Use with a message argument to simulate provider failures in handler tests.
/// </summary>
public class ThrowingChatClientFactory(Exception exception) : ClearMeasure.Bootcamp.LlmGateway.ChatClientFactory(null!)
{
    public override Task<IChatClient> GetChatClient() =>
        Task.FromResult<IChatClient>(new ThrowingChatClient(exception));
}

/// <summary>
/// Chat client that throws the given exception on every call.
/// </summary>
public sealed class ThrowingChatClient(Exception exception) : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw exception;

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}