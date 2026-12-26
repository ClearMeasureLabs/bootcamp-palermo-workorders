using System.Collections.Concurrent;
using System.Globalization;
using System.Threading.RateLimiting;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

// ReSharper disable UnusedMethodReturnValue.Global -- Qodana C6 (#9039): fluent
// IServiceCollection extension-method pattern; chained return value is by design, not always used.
namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Registers the built-in ASP.NET Core rate limiter for the API sliding-window policy.
/// Enforcement is delegated to <c>Microsoft.AspNetCore.RateLimiting</c> (see <c>app.UseRateLimiter()</c>).
/// The rejection response and the <c>X-RateLimit-*</c> response headers preserve the contract of the
/// former hand-rolled rate-limiting middleware.
/// </summary>
public static class ApiRateLimitingExtensions
{
    /// <summary>Response header reporting the configured permit limit.</summary>
    public const string HeaderLimit = "X-RateLimit-Limit";

    /// <summary>Response header reporting the permits remaining in the current window.</summary>
    public const string HeaderRemaining = "X-RateLimit-Remaining";

    /// <summary>Response header reporting the window reset as a Unix timestamp (seconds).</summary>
    public const string HeaderReset = "X-RateLimit-Reset";

    /// <summary>
    /// Binds <see cref="ApiRateLimitingOptions"/> and registers the built-in rate limiter with the
    /// <see cref="ApiRateLimiting.PolicyName"/> sliding-window policy.
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ApiRateLimitingOptions>(configuration.GetSection(ApiRateLimitingOptions.SectionName));
        // Per-host store so isolated test hosts (WebApplicationFactory) never share limiter instances.
        services.AddSingleton(new ConcurrentDictionary<string, SlidingWindowRateLimiter>(StringComparer.Ordinal));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(ApiRateLimiting.PolicyName, Partition);
            options.OnRejected = OnRejectedAsync;
        });
        return services;
    }

    /// <remarks>
    /// gRPC requests are not matched by this helper, so they are not subject to the API sliding-window policy.
    /// </remarks>
    internal static bool ShouldApplyToPath(PathString path)
    {
        if (path.StartsWithSegments(ApiPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (path.StartsWithSegments(BlazorSingleApiPath, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return path.StartsWithSegments(BlazorSingleApiPathV1, StringComparison.OrdinalIgnoreCase);
    }

    internal static string ResolvePartitionKey(HttpContext httpContext, string apiKeyHeaderName) =>
        ApiRateLimitPartitionResolver.Resolve(httpContext, apiKeyHeaderName);

    private static readonly PathString ApiPrefix = new("/api");

    private static readonly PathString BlazorSingleApiPath = new("/" + WebServiceApiRoutes.LegacyRelativeUrl);

    private static readonly PathString BlazorSingleApiPathV1 =
        new("/api/v1.0/" + WebServiceApiRoutes.AbstractPathSegment);

    private static RateLimitPartition<string> Partition(HttpContext httpContext)
    {
        var monitor = httpContext.RequestServices.GetRequiredService<IOptionsMonitor<ApiRateLimitingOptions>>();
        var opts = monitor.CurrentValue;
        if (!opts.Enabled || !ShouldApplyToPath(httpContext.Request.Path))
        {
            return RateLimitPartition.GetNoLimiter(string.Empty);
        }

        var window = TimeSpan.FromSeconds(Math.Max(1, opts.WindowSeconds));
        var partitionKey = ResolvePartitionKey(httpContext, opts.ApiKeyHeaderName);
        var limiters = httpContext.RequestServices.GetRequiredService<ConcurrentDictionary<string, SlidingWindowRateLimiter>>();
        var limiter = limiters.GetOrAdd(
            partitionKey,
            _ => new SlidingWindowRateLimiter(
                new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(1, opts.PermitLimit),
                    Window = window,
                    SegmentsPerWindow = Math.Max(1, opts.SegmentsPerWindow),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = Math.Max(0, opts.QueueLimit),
                    AutoReplenishment = true
                }));

        // The built-in limiter emits no success-path headers, so report the rate-limit headers from a
        // response hook that runs after the lease has been acquired (accurate remaining budget).
        AddRateLimitHeaders(httpContext, limiter, opts, window);

        return RateLimitPartition.Get<string>(partitionKey, _ => limiter);
    }

    private static void AddRateLimitHeaders(
        HttpContext httpContext,
        SlidingWindowRateLimiter limiter,
        ApiRateLimitingOptions opts,
        TimeSpan window)
    {
        httpContext.Response.OnStarting(() =>
        {
            var permitLimit = Math.Max(1, opts.PermitLimit);
            var remaining = limiter.GetStatistics()?.CurrentAvailablePermits ?? 0;
            httpContext.Response.Headers[HeaderLimit] = permitLimit.ToString(NumberFormatInfo.InvariantInfo);
            httpContext.Response.Headers[HeaderRemaining] =
                Math.Max(0, remaining).ToString(NumberFormatInfo.InvariantInfo);
            httpContext.Response.Headers[HeaderReset] =
                DateTimeOffset.UtcNow.Add(window).ToUnixTimeSeconds().ToString(NumberFormatInfo.InvariantInfo);
            return Task.CompletedTask;
        });
    }

    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        var monitor = httpContext.RequestServices.GetRequiredService<IOptionsMonitor<ApiRateLimitingOptions>>();
        var opts = monitor.CurrentValue;

        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        var retryAfter = Math.Max(1, opts.WindowSeconds);
        httpContext.Response.Headers.RetryAfter = retryAfter.ToString(NumberFormatInfo.InvariantInfo);
        httpContext.Response.Headers[HeaderLimit] =
            Math.Max(1, opts.PermitLimit).ToString(NumberFormatInfo.InvariantInfo);
        httpContext.Response.Headers[HeaderRemaining] = "0";
        var window = TimeSpan.FromSeconds(retryAfter);
        httpContext.Response.Headers[HeaderReset] =
            DateTimeOffset.UtcNow.Add(window).ToUnixTimeSeconds().ToString(NumberFormatInfo.InvariantInfo);

        if (!httpContext.Response.HasStarted)
        {
            httpContext.Response.ContentType = "text/plain; charset=utf-8";
            await httpContext.Response.WriteAsync("Too many requests. Please try again later.", cancellationToken);
        }
    }
}