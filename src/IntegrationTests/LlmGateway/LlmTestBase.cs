using System.Net;
using System.Reflection;
using ClearMeasure.Bootcamp.LlmGateway;

namespace ClearMeasure.Bootcamp.IntegrationTests.LlmGateway;

public abstract class LlmTestBase : IntegratedTestBase
{
    private const string ClientResultExceptionFullName = "System.ClientModel.ClientResultException";

    /// <summary>
    /// Ignores a live-LLM test (one marked <see cref="LlmTestAttribute"/>) when no chat client is configured.
    /// Stub-based tests in the same fixture always run.
    /// </summary>
    [SetUp]
    public async Task SkipWhenChatClientUnavailable()
    {
        if (!IsCurrentTestMarkedAsLlmTest())
        {
            return;
        }

        var factory = TestHost.GetRequiredService<ChatClientFactory>();
        var availability = await factory.IsChatClientAvailable();

        if (!availability.IsAvailable)
        {
            Assert.Ignore(availability.Message);
        }
    }

    /// <summary>
    /// NUnit 4 no longer exposes the runtime <see cref="MethodInfo"/> from <see cref="TestContext"/>
    /// (only a limited <c>MethodInfoAdapter</c>), so resolve the attribute by declaring type + method name.
    /// </summary>
    private static bool IsCurrentTestMarkedAsLlmTest()
    {
        var adapter = TestContext.CurrentContext.Test.MethodInfo;
        if (adapter?.DeclaringType is null)
        {
            return false;
        }

        return adapter.DeclaringType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Any(m => m.Name == adapter.Name && m.IsDefined(typeof(LlmTestAttribute), false));
    }

    /// <summary>
    /// Azure OpenAI occasionally returns HTTP 429 during CI; skip instead of failing the build.
    /// </summary>
    protected static async Task<T> ExecuteLlmAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex)
        {
            ThrowIfAzureOpenAiRateLimited(ex);
            throw;
        }
    }

    private static void ThrowIfAzureOpenAiRateLimited(Exception ex)
    {
        if (!IsAzureOpenAiRateLimited(ex))
        {
            return;
        }

        Assert.Ignore($"Skipped: Azure OpenAI rate limited (HTTP 429). {ex.Message}");
    }

    private static bool IsAzureOpenAiRateLimited(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests })
            {
                return true;
            }

            if (string.Equals(e.GetType().FullName, ClientResultExceptionFullName, StringComparison.Ordinal)
                && e.Message.Contains("429", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
