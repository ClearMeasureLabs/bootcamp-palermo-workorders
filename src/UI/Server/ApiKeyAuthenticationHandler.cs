using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Authentication handler that validates the shared API key for protected <c>/api/*</c> endpoints.
/// Replaces the former <c>ApiKeyAuthenticationMiddleware</c>; registered via
/// <see cref="Microsoft.Extensions.DependencyInjection.AuthenticationBuilderExtensions.AddScheme{TOptions,THandler}(Microsoft.AspNetCore.Authentication.AuthenticationBuilder, string, Action{TOptions}?)"/>.
/// </summary>
/// <remarks>
/// The handler performs the same path-based rules as the old middleware:
/// <list type="bullet">
/// <item>When <see cref="ApiKeyAuthenticationHandlerOptions.Enabled"/> is false or no
/// <see cref="ApiKeyAuthenticationHandlerOptions.ValidationKey"/> is configured, every request
/// is left anonymous (the endpoint stays publicly reachable).</item>
/// <item>Public <c>/api/*</c> leaves and non-API paths are left anonymous so they remain reachable
/// and are not blocked from output caching by an authenticated principal.</item>
/// <item>Protected <c>/api/*</c> leaves require a matching <c>X-Api-Key</c> header; otherwise the
/// handler returns <see cref="AuthenticateResult.NoResult"/> and the fallback authorization policy
/// (<see cref="ApiKeyFallbackAuthorizationHandler"/>) produces <c>401</c> without executing the
/// endpoint.</item>
/// </list>
/// </remarks>
public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationHandlerOptions>
{
    public const string SchemeName = "ApiKey";

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationHandlerOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Disabled or unconfigured: leave the request anonymous so it stays publicly reachable
        // (and so output caching is not blocked by an authenticated principal).
        if (!Options.Enabled || string.IsNullOrWhiteSpace(Options.ValidationKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        // Public /api/* leaves and non-API paths stay anonymous + reachable.
        if (!ApiKeyAuthenticationRules.RequiresValidation(Request.Path.Value, Options))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        // Protected /api/* leaf: require the shared key.
        if (!IsAuthorized(Request, Options.ValidationKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        return Task.FromResult(Succeeded());
    }

    private AuthenticateResult Succeeded()
    {
        var identity = new ClaimsIdentity(Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    internal static bool IsAuthorized(HttpRequest request, string expectedKey)
    {
        if (!request.Headers.TryGetValue(ApiKeyConstants.HeaderName, out var providedValues))
        {
            return false;
        }

        var provided = providedValues.FirstOrDefault();
        return !string.IsNullOrEmpty(provided) && FixedTimeEqualsUtf8(expectedKey, provided);
    }

    private static bool FixedTimeEqualsUtf8(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        if (expectedBytes.Length != providedBytes.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}

/// <summary>
/// Path-based rules deciding whether a request path requires API-key validation.
/// Preserved verbatim from the former <c>ApiKeyValidationRules</c>/<c>ApiPublicPathRules</c>.
/// </summary>
internal static class ApiKeyAuthenticationRules
{
    private static readonly HashSet<string> PublicLeaves = new(StringComparer.OrdinalIgnoreCase)
    {
        "version",
        "time",
        "ping",
        "echo",
        "tools/random",
        "tools/hash",
        "tools/timestamp-converter",
        "tools/guid-generator",
        "tools/word-count",
        "tools/work-order-statuses",
        "tools/due-date-check",
        "health",
        "health/detailed"
    };

    internal static bool RequiresValidation(string? pathValue, ApiKeyAuthenticationHandlerOptions options)
    {
        if (!options.Enabled || string.IsNullOrWhiteSpace(options.ValidationKey))
        {
            return false;
        }

        return !string.IsNullOrEmpty(pathValue)
               && IsApiPath(pathValue)
               && !IsPublicVersionOrTimePath(pathValue);
    }

    internal static bool IsApiPath(string pathValue) =>
        pathValue.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
        || pathValue.Equals("/api", StringComparison.OrdinalIgnoreCase);

    internal static bool IsPublicVersionOrTimePath(string pathValue) =>
        TryGetLeafSegment(pathValue, out var leaf) && IsPublicLeaf(leaf);

    internal static bool TryGetLeafSegment(string pathValue, out string leaf)
    {
        leaf = string.Empty;
        var segments = pathValue.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2 || !segments[0].Equals("api", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        leaf = ResolveApiLeaf(segments);
        return leaf.Length > 0;
    }

    private static string ResolveApiLeaf(string[] segments)
    {
        if (segments.Length == 2)
        {
            return segments[1];
        }

        return segments[1].StartsWith('v')
            ? string.Join('/', segments.Skip(2))
            : string.Join('/', segments.Skip(1));
    }

    internal static bool IsPublicLeaf(string leaf) => PublicLeaves.Contains(leaf);
}