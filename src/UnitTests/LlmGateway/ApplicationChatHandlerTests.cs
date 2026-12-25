using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UnitTests.Core.Queries;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using System.ClientModel;

namespace ClearMeasure.Bootcamp.UnitTests.LlmGateway;

[TestFixture]
public class ApplicationChatHandlerTests
{
    [Test]
    public void BuildChatMessages_WhenHistoryEmpty_IncludesSystemAndUserPrompt()
    {
        var query = new ApplicationChatQuery("List open work orders", "tlovejoy");

        var messages = ApplicationChatHandler.BuildChatMessages(query);

        // LLM3: static prompts moved to ChatOptions.Instructions; only the
        // logged-in-user system message remains in the list.
        messages.Count.ShouldBe(2);
        messages[0].Role.ShouldBe(ChatRole.System);
        messages[0].Text.ShouldContain("tlovejoy");
        messages[1].Role.ShouldBe(ChatRole.User);
        messages[1].Text.ShouldBe("List open work orders");
    }

    [Test]
    public void BuildInstructions_WhenCalled_ContainsAllStaticPrompts()
    {
        var instructions = ApplicationChatPrompts.BuildInstructions();

        instructions.ShouldContain("work order management application");
        instructions.ShouldContain("create-dated-work-orders");
        instructions.ShouldContain("Be brief");
    }

    [Test]
    public void BuildChatMessages_WhenHistoryHasUserAndAssistant_MapsRoles()
    {
        var query = new ApplicationChatQuery("follow up", "gwillie")
        {
            ChatHistory =
            [
                new ChatHistoryMessage("user", "hello"),
                new ChatHistoryMessage("assistant", "hi there"),
                new ChatHistoryMessage("other", "treated as assistant")
            ]
        };

        var messages = ApplicationChatHandler.BuildChatMessages(query);

        messages.Count.ShouldBe(5);
        messages[1].Role.ShouldBe(ChatRole.User);
        messages[1].Text.ShouldBe("hello");
        messages[2].Role.ShouldBe(ChatRole.Assistant);
        messages[2].Text.ShouldBe("hi there");
        messages[3].Role.ShouldBe(ChatRole.Assistant);
        messages[3].Text.ShouldBe("treated as assistant");
        messages[4].Role.ShouldBe(ChatRole.User);
        messages[4].Text.ShouldBe("follow up");
    }

    [Test]
    public void ToResult_WhenTextEmptyButMessagesHaveAssistant_ReturnsTextFromMessages()
    {
        var response = new ChatResponse(
        [
            new ChatMessage(ChatRole.Assistant, ""),
            new ChatMessage(ChatRole.Assistant, "WO-1 due 2026-08-29")
        ]);

        var result = ApplicationChatHandler.ToResult(response);

        result.Text.ShouldBe("WO-1 due 2026-08-29");
    }

    [Test]
    public void ToResult_WhenTextPresent_ReturnsText()
    {
        var response = new ChatResponse([new ChatMessage(ChatRole.Assistant, "already set")]);

        var result = ApplicationChatHandler.ToResult(response);

        result.Text.ShouldBe("already set");
    }

    [Test]
    public async Task Handle_WhenClientThrowsHttpRequestException_ReturnsFriendlyMessage()
    {
        var factory = new ThrowingChatClientFactory(new HttpRequestException("content_filter"));
        var handler = new ApplicationChatHandler(factory, new StubToolProvider(), NullLogger<ApplicationChatHandler>.Instance);
        var query = new ApplicationChatQuery("bad prompt", "tlovejoy");

        var result = await handler.Handle(query, CancellationToken.None);

        result.Text.ShouldBe(ApplicationChatHandler.FriendlyProviderErrorMessage);
    }

    [Test]
    public async Task Handle_WhenClientThrowsTaskCanceledException_ReturnsFriendlyMessage()
    {
        var factory = new ThrowingChatClientFactory(new TaskCanceledException("timeout"));
        var handler = new ApplicationChatHandler(factory, new StubToolProvider(), NullLogger<ApplicationChatHandler>.Instance);
        var query = new ApplicationChatQuery("slow prompt", "tlovejoy");

        var result = await handler.Handle(query, CancellationToken.None);

        result.Text.ShouldBe(ApplicationChatHandler.FriendlyProviderErrorMessage);
    }

    [Test]
    public async Task Handle_WhenClientThrowsClientResultException_ReturnsFriendlyMessage()
    {
        var factory = new ThrowingChatClientFactory(new ClientResultException("content_filter"));
        var handler = new ApplicationChatHandler(factory, new StubToolProvider(), NullLogger<ApplicationChatHandler>.Instance);
        var query = new ApplicationChatQuery("bad prompt", "tlovejoy");

        var result = await handler.Handle(query, CancellationToken.None);

        result.Text.ShouldBe(ApplicationChatHandler.FriendlyProviderErrorMessage);
    }

    [Test]
    public void ApplicationChatResult_ShouldRoundTripThroughWebServiceMessage()
    {
        var dto = new ApplicationChatResult("WO-1 due 2026-08-29\nWO-2 due 2026-09-05");
        var rehydrated = RemotableRequestTests.SimulateRemoteObject(dto);
        rehydrated.Text.ShouldBe(dto.Text);
    }

    private sealed class ThrowingChatClientFactory(Exception exception) : ChatClientFactory(null!)
    {
        public override Task<IChatClient> GetChatClient() =>
            Task.FromResult<IChatClient>(new ThrowingChatClient(exception));
    }

    private sealed class ThrowingChatClient(Exception exception) : IChatClient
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

    private sealed class StubToolProvider : IToolProvider
    {
        public Task<IList<AITool>> GetToolsAsync() => Task.FromResult<IList<AITool>>([]);
    }

}
