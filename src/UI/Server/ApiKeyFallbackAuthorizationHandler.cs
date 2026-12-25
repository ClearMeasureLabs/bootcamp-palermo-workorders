using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Marker authorization requirement used by the API-key fallback policy so that
/// <see cref="ApiKeyFallbackAuthorizationHandler"/> can decide per-path whether anonymous
/// access is allowed.
/// </summary>
internal sealed class ApiKeyFallbackAuthorizationRequirement : IAuthorizationRequirement
{
    internal static ApiKeyFallbackAuthorizationRequirement Instance { get; } = new();
}

/// <summary>
/// Fallback authorization handler paired with the API-key authentication scheme.
/// <para>
/// The former <c>ApiKeyAuthenticationMiddleware</c> enforced reachability purely by path: public
/// leaves and non-API paths were always reachable, while protected <c>/api/*</c> leaves required a
/// matching <c>X-Api-Key</c>. With the built-in authentication/authorization pipeline the
/// authentication handler deliberately leaves public and disabled requests <em>anonymous</em> (so
/// output caching is not blocked by an authenticated principal), which means a blanket
/// <c>RequireAuthenticatedUser</c> fallback would wrongly reject those public endpoints.
/// </para>
/// <para>
/// This handler reproduces the old path-based contract: paths that do not require validation are
/// allowed anonymously, and protected <c>/api/*</c> paths require the authenticated principal
/// produced by <see cref="ApiKeyAuthenticationHandler"/> (i.e. a valid <c>X-Api-Key</c>). When the
/// principal is missing the policy fails and the pipeline returns <c>401</c> without executing the
/// endpoint.
/// </para>
/// </summary>
internal sealed class ApiKeyFallbackAuthorizationHandler
    : AuthorizationHandler<ApiKeyFallbackAuthorizationRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ApiKeyFallbackAuthorizationRequirement requirement)
    {
        // For endpoint-based authorization the resource is the HttpContext.
        if (context.Resource is not HttpContext httpContext)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // AddScheme configures the options as NAMED options keyed by the scheme name (the auth
        // handler resolves them via OptionsMonitor.Get(Scheme.Name)). Resolve the same named
        // instance here; the default/unnamed IOptions instance is never configured.
        var options = httpContext.RequestServices
            .GetRequiredService<IOptionsMonitor<ApiKeyAuthenticationHandlerOptions>>()
            .Get(ApiKeyAuthenticationHandler.SchemeName);

        // Public / disabled / non-API path: reachable anonymously (former middleware behavior).
        if (!ApiKeyAuthenticationRules.RequiresValidation(httpContext.Request.Path.Value, options))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Protected /api/* path: require the authenticated principal from a valid API key.
        if (context.User.Identity is { IsAuthenticated: true })
        {
            context.Succeed(requirement);
        }
        // Otherwise the policy is left un-satisfied and the pipeline returns 401.

        return Task.CompletedTask;
    }
}