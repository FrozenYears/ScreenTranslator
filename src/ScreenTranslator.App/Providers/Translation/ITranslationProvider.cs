using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Translation;

public interface ITranslationProvider
{
    string Name { get; }

    Task<TranslationResult> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken);
}
