using Azure;
using Azure.AI.OpenAI;
using ClearMeasure.Bootcamp.Core;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace ClearMeasure.Bootcamp.LlmGateway;

public class ChatClientFactory
{
    private readonly IBus? _bus;
    private readonly IOptions<ChatClientConfig>? _options;
    private readonly SemaphoreSlim _clientGate = new(1, 1);
    private IChatClient? _cachedClient;

    /// <summary>
    /// Backwards-compatible constructor used by existing callers and tests.
    /// Configuration is resolved through the bus (<see cref="ChatClientConfigQuery"/>).
    /// </summary>
    public ChatClientFactory(IBus bus)
        : this(bus, options: null)
    {
    }

    /// <summary>
    /// LLM1: prefers <see cref="IOptions{T}"/>-bound configuration over the per-call
    /// bus query. The bus remains a fallback for hosts that have not bound the options.
    /// </summary>
    public ChatClientFactory(IBus? bus, IOptions<ChatClientConfig>? options)
    {
        _bus = bus;
        _options = options;
    }

    /// <summary>
    /// Returns whether chat client configuration is present and usable.
    /// Virtual for unit-test stubs of dependent health checks.
    /// </summary>
    public virtual async Task<ChatClientAvailabilityResult> IsChatClientAvailable()
    {
        var config = await ResolveConfigAsync();
        return ChatClientConfigValidator.Validate(config);
    }

    /// <summary>
    /// Builds the shared chat client from configured Azure OpenAI settings.
    /// LLM1: the client (and its underlying AzureOpenAIClient) is created once and
    /// cached for the factory lifetime instead of per call.
    /// Virtual for unit-test stubs of dependent health checks.
    /// </summary>
    public virtual async Task<IChatClient> GetChatClient()
    {
        if (_cachedClient is not null)
        {
            return _cachedClient;
        }

        await _clientGate.WaitAsync();
        try
        {
            if (_cachedClient is not null)
            {
                return _cachedClient;
            }

            var config = await ResolveConfigAsync();
            var apiKey = config.AiOpenAiApiKey
                ?? throw new InvalidOperationException("AI_OpenAI_ApiKey is not configured.");

            IChatClient innerClient = BuildAzureOpenAiChatClient(config, apiKey);

            // LLM2: MEAI OpenTelemetry (GenAI semantic conventions) replaces the
            // hand-rolled TracingChatClient; sensitive payloads stay out of telemetry.
            _cachedClient = innerClient
                .AsBuilder()
                .UseFunctionInvocation()
                .UseOpenTelemetry(sourceName: "ChurchBulletin.LlmGateway",
                    configure: telemetry => telemetry.EnableSensitiveData = false)
                .Build();

            return _cachedClient;
        }
        finally
        {
            _clientGate.Release();
        }
    }

    private async Task<ChatClientConfig> ResolveConfigAsync()
    {
        if (_options is not null)
        {
            var fromOptions = _options.Value;
            if (!string.IsNullOrEmpty(fromOptions.AiOpenAiApiKey)
                || !string.IsNullOrEmpty(fromOptions.AiOpenAiUrl)
                || !string.IsNullOrEmpty(fromOptions.AiOpenAiModel))
            {
                return fromOptions;
            }
        }

        if (_bus is not null)
        {
            return await _bus.Send(new ChatClientConfigQuery());
        }

        throw new InvalidOperationException("Chat client configuration is not available.");
    }

    private static IChatClient BuildAzureOpenAiChatClient(ChatClientConfig config, string apiKey)
    {
        var openAiUrl = config.AiOpenAiUrl;
        var openAiModel = config.AiOpenAiModel;

        var credential = new AzureKeyCredential(apiKey ?? throw new InvalidOperationException());
        var uri = new Uri(openAiUrl ?? throw new InvalidOperationException());
        var openAiClient = new AzureOpenAIClient(uri, credential);

        ChatClient chatClient = openAiClient.GetChatClient(openAiModel);
        return chatClient.AsIChatClient();
    }
}