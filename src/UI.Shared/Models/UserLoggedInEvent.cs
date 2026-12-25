// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable NotAccessedPositionalProperty.Local
namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>
/// Raised when a user successfully signs in.
/// </summary>
public record UserLoggedInEvent(string LoginModelUsername);