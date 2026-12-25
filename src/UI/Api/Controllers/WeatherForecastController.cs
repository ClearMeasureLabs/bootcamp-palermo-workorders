using Asp.Versioning;
using ClearMeasure.Bootcamp.Core.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace ClearMeasure.Bootcamp.UI.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("[controller]")]
[Route($"{ApiRoutes.VersionedApiPrefix}/[controller]")]
[EnableRateLimiting(ApiRateLimiting.PolicyName)]
public class WeatherForecastController(
    ILogger<WeatherForecastController> logger,
    TimeProvider time) : ControllerBase
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    /// <summary>
    /// Returns a JSON array of five sample weather-forecast entries (output-cached).
    /// </summary>
    [HttpGet]
    [OutputCache(PolicyName = OutputCachePolicyNames.WeatherSample)]
    public IActionResult Get()
    {
        // _logger.LogError("LogError Get Weather");
        // _logger.LogCritical("LogCritical Get Weather");
        logger.LogDebug("LogDebug Get Weather");
        logger.LogInformation("LogInformation Get Weather");
        logger.LogTrace("LogTrace Get Weather");
        // _logger.LogWarning("LogWarning Get Weather");
        var now = time.GetUtcNow().DateTime;
        var forecasts = Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = now.AddDays(index),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        var etag = ConditionalGetEtag.CreateWeakEtagForJson(forecasts);
        Response.Headers.ETag = etag.ToString();
        if (ConditionalGetEtag.IfNoneMatchIncludesEtag(Request, etag))
            return StatusCode(StatusCodes.Status304NotModified);
        return ConditionalGetEtag.JsonContent(forecasts);
    }
}