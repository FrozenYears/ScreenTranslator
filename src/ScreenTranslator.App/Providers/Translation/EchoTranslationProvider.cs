using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Translation;

public sealed class EchoTranslationProvider : ITranslationProvider
{
    public string Name => "echo";

    public Task<TranslationResult> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(new TranslationResult(text));
    }
}
