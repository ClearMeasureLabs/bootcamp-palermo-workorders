using Microsoft.AspNetCore.Authentication;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Options for the API-key authentication scheme.
/// </summary>
public class ApiKeyAuthenticationHandlerOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// Configuration section name for binding (e.g., "ApiKeyAuthentication").
    /// </summary>
    public const string SectionName = "ApiKeyAuthentication";

    /// <summary>
    /// Whether API-key authentication is enabled.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// The expected API key value. Empty or whitespace disables validation.
    /// </summary>
    public string ValidationKey { get; set; } = string.Empty;
}