using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.UnitTests.TestDoubles;

/// <summary>
/// Shared stub translation service for unit tests.
/// </summary>
public class StubTranslationService : ITranslationService
{
    public string? LastText { get; private set; }
    public string? LastTargetLanguage { get; private set; }

    public Task<string> TranslateAsync(string text, string targetLanguageCode)
    {
        LastText = text;
        LastTargetLanguage = targetLanguageCode;
        return Task.FromResult(text);
    }
}