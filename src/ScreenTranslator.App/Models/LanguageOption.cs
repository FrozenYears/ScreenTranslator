namespace ScreenTranslator.App.Models;

public sealed record LanguageOption(string DisplayName, string TranslationCode, string TesseractCode)
{
    public override string ToString() => DisplayName;
}
