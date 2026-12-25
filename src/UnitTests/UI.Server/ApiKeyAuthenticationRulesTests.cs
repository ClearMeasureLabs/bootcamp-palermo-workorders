using ClearMeasure.Bootcamp.UI.Server;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// Unit tests for the path-based rules that decide whether a request path requires API-key
/// validation. These rules replaced the former <c>ApiKeyValidationRules</c>/<c>ApiPublicPathRules</c>
/// helpers that lived inside <c>ApiKeyAuthenticationMiddleware</c>.
/// </summary>
[TestFixture]
public class ApiKeyAuthenticationRulesTests
{
    [TestCase("/api/health", true)]
    [TestCase("/api/health/detailed", true)]
    [TestCase("/api/v1.0/health", true)]
    [TestCase("/api/v1.0/health/detailed", true)]
    [TestCase("/api/diagnostics", false)]
    [TestCase("/api/v1.0/diagnostics", false)]
    [TestCase("/api/version", true)]
    [TestCase("/api/v1.0/version", true)]
    [TestCase("/api/time", true)]
    [TestCase("/api/v1.0/time", true)]
    [TestCase("/api/ping", true)]
    [TestCase("/api/v1.0/ping", true)]
    [TestCase("/api/echo", true)]
    [TestCase("/api/v1.0/echo", true)]
    [TestCase("/api/WeatherForecast", false)]
    [TestCase("/api/status/environment", false)]
    [TestCase("/api/v1.0/status/environment", false)]
    public void RequiresValidation_ReturnsExpected_When_PathAndOptions(string path, bool expectPublicSkip)
    {
        var options = new ApiKeyAuthenticationHandlerOptions { Enabled = true, ValidationKey = "secret" };
        var shouldValidate = ApiKeyAuthenticationRules.RequiresValidation(path, options);
        if (expectPublicSkip)
        {
            shouldValidate.ShouldBeFalse();
        }
        else
        {
            shouldValidate.ShouldBeTrue();
        }
    }

    [Test]
    public void RequiresValidation_ReturnsFalse_When_Disabled()
    {
        var options = new ApiKeyAuthenticationHandlerOptions { Enabled = false, ValidationKey = "x" };
        ApiKeyAuthenticationRules.RequiresValidation("/api/health", options).ShouldBeFalse();
    }

    [Test]
    public void RequiresValidation_ReturnsFalse_When_KeyEmpty()
    {
        var options = new ApiKeyAuthenticationHandlerOptions { Enabled = true, ValidationKey = "" };
        ApiKeyAuthenticationRules.RequiresValidation("/api/health", options).ShouldBeFalse();
    }

    [Test]
    public void RequiresValidation_ReturnsFalse_When_PathNotApi()
    {
        var options = new ApiKeyAuthenticationHandlerOptions { Enabled = true, ValidationKey = "x" };
        ApiKeyAuthenticationRules.RequiresValidation("/mcp", options).ShouldBeFalse();
    }

    [TestCase("/api/version", true)]
    [TestCase("/api/v1.0/version", true)]
    [TestCase("/api/time", true)]
    [TestCase("/api/v1.0/ping", true)]
    [TestCase("/api/tools/random", true)]
    [TestCase("/api/v1.0/tools/random", true)]
    [TestCase("/api/tools/hash", true)]
    [TestCase("/api/v1.0/tools/hash", true)]
    [TestCase("/api/tools/timestamp-converter", true)]
    [TestCase("/api/v1.0/tools/timestamp-converter", true)]
    [TestCase("/api/tools/guid-generator", true)]
    [TestCase("/api/v1.0/tools/guid-generator", true)]
    [TestCase("/api/health", true)]
    [TestCase("/api/health/detailed", true)]
    [TestCase("/api/v1.0/health", true)]
    [TestCase("/api/v1.0/health/detailed", true)]
    [TestCase("/api/status/environment", false)]
    [TestCase("/api/v1.0/status/environment", false)]
    [TestCase("/api/workorders", false)]
    [TestCase("/mcp", false)]
    public void IsPublicVersionOrTimePath_ReturnsExpected(string path, bool expectedPublic)
    {
        ApiKeyAuthenticationRules.IsPublicVersionOrTimePath(path).ShouldBe(expectedPublic);
    }

    [TestCase("/api/version", "version")]
    [TestCase("/api/v1.0/time", "time")]
    [TestCase("/api/tools/random", "tools/random")]
    [TestCase("/api/v1.0/tools/random", "tools/random")]
    [TestCase("/api/tools/hash", "tools/hash")]
    [TestCase("/api/v1.0/tools/hash", "tools/hash")]
    [TestCase("/api/tools/timestamp-converter", "tools/timestamp-converter")]
    [TestCase("/api/v1.0/tools/timestamp-converter", "tools/timestamp-converter")]
    [TestCase("/api/tools/guid-generator", "tools/guid-generator")]
    [TestCase("/api/v1.0/tools/guid-generator", "tools/guid-generator")]
    [TestCase("/api/health", "health")]
    [TestCase("/api/health/detailed", "health/detailed")]
    [TestCase("/api/v1.0/health/detailed", "health/detailed")]
    public void TryGetLeafSegment_ReturnsLeaf(string path, string expectedLeaf)
    {
        ApiKeyAuthenticationRules.TryGetLeafSegment(path, out var leaf).ShouldBeTrue();
        leaf.ShouldBe(expectedLeaf);
    }

    [Test]
    public void ApiKeyAuthenticationRules_Should_TreatDetailedHealthAsPublic()
    {
        string[] publicHealthPaths =
        [
            "/api/health",
            "/api/health/detailed",
            "/api/v1.0/health",
            "/api/v1.0/health/detailed"
        ];

        foreach (var path in publicHealthPaths)
        {
            ApiKeyAuthenticationRules.TryGetLeafSegment(path, out var leaf).ShouldBeTrue(path);
            ApiKeyAuthenticationRules.IsPublicLeaf(leaf).ShouldBeTrue(path);
            ApiKeyAuthenticationRules.IsPublicVersionOrTimePath(path).ShouldBeTrue(path);
            ApiKeyAuthenticationRules.RequiresValidation(
                path,
                new ApiKeyAuthenticationHandlerOptions { Enabled = true, ValidationKey = "secret" })
                .ShouldBeFalse(path);
        }
    }
}