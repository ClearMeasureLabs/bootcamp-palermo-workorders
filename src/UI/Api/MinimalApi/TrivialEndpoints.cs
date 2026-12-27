using System.Globalization;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using Asp.Versioning;
using Asp.Versioning.Builder;
using ClearMeasure.Bootcamp.Core.Model;

namespace ClearMeasure.Bootcamp.UI.Api.MinimalApi;

/// <summary>
/// Maps the trivial single-action API endpoints (ping, time, weather forecast, tool utilities, feature flags)
/// as minimal APIs with URL-segment API versioning, replacing the former MVC controllers.
/// </summary>
public static class TrivialEndpoints
{
    /// <summary>
    /// Maps all trivial endpoints for both the unversioned (<c>api/...</c>) and versioned
    /// (<c>api/v{version:apiVersion}/...</c>) route templates.
    /// </summary>
    public static IEndpointRouteBuilder MapTrivialEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var versionSet = endpoints.NewApiVersionSet("Trivial")
            .HasApiVersion(new ApiVersion(1, 0))
            .Build();

        MapPing(endpoints, versionSet);
        MapTime(endpoints, versionSet);
        MapWeatherForecast(endpoints, versionSet);
        MapToolsGuidGenerator(endpoints, versionSet);
        MapToolsRandom(endpoints, versionSet);
        MapToolsWorkOrderStatuses(endpoints, versionSet);
        MapFeatureFlags(endpoints, versionSet);

        return endpoints;
    }

    private static void MapPing(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        static IResult GetPing() => Results.Text("pong", "text/plain; charset=utf-8");

        endpoints.MapGet("api/ping", GetPing)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
        endpoints.MapGet($"{ApiRoutes.VersionedApiPrefix}/ping", GetPing)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }

    private static void MapTime(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        static IResult GetTime(TimeProvider timeProvider, HttpContext httpContext)
        {
            var text = timeProvider.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
            var etag = ConditionalGetEtag.CreateWeakEtagForPlainText(text);
            httpContext.Response.Headers.ETag = etag.ToString();
            if (ConditionalGetEtag.IfNoneMatchIncludesEtag(httpContext.Request, etag))
                return Results.StatusCode(StatusCodes.Status304NotModified);

            return Results.Text(text, "text/plain; charset=utf-8");
        }

        endpoints.MapGet("api/time", GetTime)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
        endpoints.MapGet($"{ApiRoutes.VersionedApiPrefix}/time", GetTime)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }

    private static void MapWeatherForecast(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        static IResult Handler(HttpContext httpContext, ILoggerFactory loggerFactory, TimeProvider time)
        {
            var logger = loggerFactory.CreateLogger("WeatherForecast");
            logger.LogDebug("LogDebug Get Weather");
            logger.LogInformation("LogInformation Get Weather");
            logger.LogTrace("LogTrace Get Weather");

            var now = time.GetUtcNow().DateTime;
            var forecasts = Enumerable.Range(1, 5).Select(index => new WeatherForecast
                {
                    Date = now.AddDays(index),
                    TemperatureC = Random.Shared.Next(-20, 55),
                    Summary = Summaries[Random.Shared.Next(Summaries.Length)]
                })
                .ToArray();

            var etag = ConditionalGetEtag.CreateWeakEtagForJson(forecasts);
            httpContext.Response.Headers.ETag = etag.ToString();
            if (ConditionalGetEtag.IfNoneMatchIncludesEtag(httpContext.Request, etag))
                return Results.StatusCode(StatusCodes.Status304NotModified);

            var json = JsonSerializer.Serialize(forecasts, ConditionalGetEtag.JsonSerializerOptions);
            return Results.Content(json, "application/json; charset=utf-8");
        }

        // The MVC controller used [Route("[controller]")] → root-level "WeatherForecast" (unversioned)
        // plus the versioned api/v{version}/WeatherForecast template. Preserve both.
        // The unversioned root path was outside the old ShouldApplyToPath gate, so it stays unlimited.
        endpoints.MapGet("WeatherForecast", Handler)
            .CacheOutput(OutputCachePolicyNames.WeatherSample);
        endpoints.MapGet($"{ApiRoutes.VersionedApiPrefix}/WeatherForecast", Handler)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .CacheOutput(OutputCachePolicyNames.WeatherSample)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }

    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    private static void MapToolsGuidGenerator(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        const int defaultCount = 1;
        const int maxCount = 100;

        static IResult Post(int? count, HttpContext httpContext)
        {
            var value = count ?? defaultCount;
            if (value < defaultCount || value > maxCount)
            {
                return Results.Problem(
                    detail: $"Query parameter 'count' must be between {defaultCount} and {maxCount} inclusive.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var guids = new string[value];
            for (var i = 0; i < value; i++)
            {
                guids[i] = Guid.NewGuid().ToString("D");
            }

            return Results.Json(guids, contentType: MediaTypeNames.Application.Json);
        }

        endpoints.MapPost("api/tools/guid-generator", Post)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
        endpoints.MapPost($"{ApiRoutes.VersionedApiPrefix}/tools/guid-generator", Post)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }

    private static void MapToolsRandom(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        static IResult Get(string? type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                return Results.Problem(
                    detail: "Query parameter 'type' is required. Supported values: number, string, uuid, color.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (!Generators.TryGetValue(type.Trim(), out var generator))
            {
                return Results.Problem(
                    detail: $"Unknown type '{type}'. Supported values: number, string, uuid, color.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Results.Text(generator(), "text/plain; charset=utf-8");
        }

        endpoints.MapGet("api/tools/random", Get)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
        endpoints.MapGet($"{ApiRoutes.VersionedApiPrefix}/tools/random", Get)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }

    private const string AlphanumericChars =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    private const int AlphanumericLength = 12;

    private static readonly Dictionary<string, Func<string>> Generators =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["number"] = () => Random.Shared.Next().ToString(CultureInfo.InvariantCulture),
            ["string"] = GenerateAlphanumeric,
            ["uuid"] = static () => Guid.NewGuid().ToString("D"),
            ["color"] = static () => $"#{Random.Shared.Next(0x1000000):X6}"
        };

    private static string GenerateAlphanumeric()
    {
        var buffer = new StringBuilder(AlphanumericLength);
        for (var i = 0; i < AlphanumericLength; i++)
        {
            buffer.Append(AlphanumericChars[Random.Shared.Next(AlphanumericChars.Length)]);
        }

        return buffer.ToString();
    }

    private static void MapToolsWorkOrderStatuses(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        static IResult Get()
        {
            var statuses = WorkOrderStatus.GetAllItems()
                .OrderBy(s => s.SortBy)
                .Select(s => new WorkOrderStatusDto(s.Code, s.Key, s.FriendlyName, s.SortBy))
                .ToArray();

            return Results.Json(statuses, contentType: MediaTypeNames.Application.Json);
        }

        endpoints.MapGet("api/tools/work-order-statuses", Get)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
        endpoints.MapGet($"{ApiRoutes.VersionedApiPrefix}/tools/work-order-statuses", Get)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }

    private static void MapFeatureFlags(IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        static IResult Get()
        {
            var json = JsonSerializer.Serialize(FeatureFlagsCatalog.All, ConditionalGetEtag.JsonSerializerOptions);
            return Results.Content(json, "application/json; charset=utf-8");
        }

        endpoints.MapGet("api/features/flags", Get)
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
        endpoints.MapGet($"{ApiRoutes.VersionedApiPrefix}/features/flags", Get)
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireRateLimiting(ApiRateLimiting.PolicyName);
    }
}

/// <summary>
/// Represents a single work order status entry for the discovery endpoint.
/// </summary>
public record WorkOrderStatusDto(string Code, string Key, string FriendlyName, byte SortBy);