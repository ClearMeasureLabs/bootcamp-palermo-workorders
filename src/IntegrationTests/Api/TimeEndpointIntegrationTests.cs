using System.Globalization;
using System.Net;
using ClearMeasure.Bootcamp.UnitTests.UI.Server;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// Endpoint coverage for the minimal-API <c>/api/time</c> and <c>/api/v1.0/time</c> routes
/// (replaces the former <c>TimeController</c> unit tests).
/// </summary>
[TestFixture]
public class TimeEndpointIntegrationTests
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

    [TestCase("/api/time")]
    [TestCase("/api/v1.0/time")]
    public async Task Should_Return200AndIso8601RoundtripUtcPlainText(string path)
    {
        var response = await _client!.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        mediaType.ShouldNotBeNull();
        mediaType.ShouldContain("text/plain");

        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotBeNullOrWhiteSpace();

        // The handler formats TimeProvider.GetUtcNow() with the round-trip ("O") format.
        DateTimeOffset.TryParseExact(
            body,
            "O",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _).ShouldBeTrue();
    }
}