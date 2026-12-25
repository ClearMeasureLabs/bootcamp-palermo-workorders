using DbUp.Engine.Output;
using Spectre.Console;

namespace ClearMeasure.Bootcamp.Database.Console;

/// <summary>
/// A quiet DbUp logger that suppresses informational messages.
/// Only warnings and errors are written to the console.
/// </summary>
public class QuietLog : IUpgradeLog
{
    public void LogTrace(string format, params object[] args)
    {
        // Suppressed
    }

    public void LogDebug(string format, params object[] args)
    {
        // Suppressed
    }

    public void LogInformation(string format, params object[] args)
    {
        var message = string.Format(format, args);
        if (message.Contains(".sql", StringComparison.OrdinalIgnoreCase))
        {
            AnsiConsole.MarkupLine(message.EscapeMarkup());
        }
    }

    public void LogWarning(string format, params object[] args)
    {
        var message = $"[WARNING] {string.Format(format, args)}";
        AnsiConsole.MarkupLine($"[yellow]{message.EscapeMarkup()}[/]");
    }

    public void LogError(string format, params object[] args)
    {
        var message = $"[ERROR] {string.Format(format, args)}";
        AnsiConsole.MarkupLine($"[red]{message.EscapeMarkup()}[/]");
    }

    public void LogError(Exception ex, string format, params object[] args)
    {
        var message = $"[ERROR] {string.Format(format, args)}";
        AnsiConsole.MarkupLine($"[red]{message.EscapeMarkup()}[/]");
        var detail = string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message;
        AnsiConsole.MarkupLine($"[red]{detail.EscapeMarkup()}[/]");
    }
}