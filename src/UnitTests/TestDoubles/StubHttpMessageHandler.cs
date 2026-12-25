namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Shared stub HTTP message handler for unit tests.
/// </summary>
public class StubHttpMessageHandler(object? responseBody = null) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = new HttpResponseMessage
        {
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = responseBody != null 
                ? new StringContent(System.Text.Json.JsonSerializer.Serialize(responseBody), System.Text.Encoding.UTF8, "application/json")
                : new StringContent("")
        };
        return Task.FromResult(response);
    }
}