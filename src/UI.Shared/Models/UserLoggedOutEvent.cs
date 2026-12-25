// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable NotAccessedPositionalProperty.Local
namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>
/// Raised when a user signs out of the application.
/// </summary>
public record UserLoggedOutEvent(string? Username);