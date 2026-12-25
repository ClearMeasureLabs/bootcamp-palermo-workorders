using System.Net;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UnitTests.UI.Server;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// Endpoint coverage for the minimal-API <c>/WeatherForecast</c> and <c>/api/v1.0/WeatherForecast</c> routes
/// (replaces the former <c>WeatherForecastController</c> unit tests).
/// </summary>
[TestFixture]
public class WeatherForecastEndpointIntegrationTests
{
    private DiagnosticsWebApplicationFactory? _factory;
    private HttpClient? _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new DiagnosticsWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [TestCase("/WeatherForecast")]
    [TestCase("/api/v1.0/WeatherForecast")]
    public async Task Should_Return200WithFiveForecastsAndEtag(string path)
    {
        var response = await _client!.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        mediaType.ShouldNotBeNull();
        mediaType.ShouldContain("application/json");

        var etag = response.Headers.ETag?.ToString();
        etag.ShouldNotBeNullOrWhiteSpace();

        var body = await response.Content.ReadAsStringAsync();
        var forecasts = JsonSerializer.Deserialize<WeatherForecast[]>(body, ConditionalGetEtag.JsonSerializerOptions);
        forecasts.ShouldNotBeNull();
        forecasts.Length.ShouldBe(5);
    }
}