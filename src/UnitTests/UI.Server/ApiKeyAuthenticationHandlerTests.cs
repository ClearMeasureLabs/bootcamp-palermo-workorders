using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// Unit tests for the API-key authentication handler's key-comparison logic.
/// Path-based rule tests live in <see cref="ApiKeyAuthenticationRulesTests"/>.
/// </summary>
[TestFixture]
public class ApiKeyAuthenticationHandlerTests
{
    [Test]
    public void IsAuthorized_ReturnsTrue_WhenKeyMatches()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers["X-API-Key"] = "secret";
        ApiKeyAuthenticationHandler.IsAuthorized(request, "secret").ShouldBeTrue();
    }

    [Test]
    public void IsAuthorized_ReturnsFalse_WhenKeyMissing()
    {
        var request = new DefaultHttpContext().Request;
        ApiKeyAuthenticationHandler.IsAuthorized(request, "secret").ShouldBeFalse();
    }

    [Test]
    public void IsAuthorized_ReturnsFalse_WhenKeyMismatch()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers["X-API-Key"] = "wrong";
        ApiKeyAuthenticationHandler.IsAuthorized(request, "secret").ShouldBeFalse();
    }
}