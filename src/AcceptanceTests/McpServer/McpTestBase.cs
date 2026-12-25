// ReSharper disable MethodHasAsyncOverload -- Qodana P5 (#9440): synchronous TestContext.Out.WriteLine diagnostics/setup are intentional

using ClearMeasure.Bootcamp.LlmGateway;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace ClearMeasure.Bootcamp.AcceptanceTests.McpServer;

/// <summary>
/// Base fixture for MCP acceptance tests. Provides shared connect/teardown boilerplate.
/// </summary>
public abstract class McpTestBase : IDisposable
{
    protected McpTestHelper? McpHelper { get; private set; }

    protected virtual bool RequiresChatClient => true;

    [SetUp]
    public async Task McpSetUpAsync()
    {
        if (RequiresChatClient)
        {
            await AcceptanceTestBase.SkipIfNoChatClient();
        }

        var factory = TestHost.GetRequiredService<ChatClientFactory>();
        McpHelper = new McpTestHelper(factory);
        await McpHelper.ConnectAsync();
    }

    [TearDown]
    public void McpTearDown()
    {
        McpHelper?.Dispose();
        McpHelper = null;
    }

    protected McpTestHelper Helper => McpHelper ?? throw new InvalidOperationException("McpHelper not initialized");

    public void Dispose()
    {
        McpHelper?.Dispose();
    }
}