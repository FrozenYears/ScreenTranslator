using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Services;

public static class LanguageCatalog
{
    public static IReadOnlyList<LanguageOption> SourceLanguages { get; } =
    [
        new("自动检测", "auto", "eng"),
        new("韩语", "ko", "kor"),
        new("英语", "en", "eng"),
        new("简体中文", "zh", "chi_sim"),
        new("日语", "ja", "jpn"),
        new("繁体中文", "zh-TW", "chi_tra"),
        new("法语", "fr", "fra"),
        new("德语", "de", "deu"),
        new("西班牙语", "es", "spa"),
        new("俄语", "ru", "rus")
    ];

    public static IReadOnlyList<LanguageOption> TargetLanguages { get; } =
    [
        new("简体中文", "zh", "chi_sim"),
        new("繁体中文", "zh-TW", "chi_tra"),
        new("英语", "en", "eng"),
        new("韩语", "ko", "kor"),
        new("日语", "ja", "jpn"),
        new("法语", "fr", "fra"),
        new("德语", "de", "deu"),
        new("西班牙语", "es", "spa"),
        new("俄语", "ru", "rus")
    ];

    public static IReadOnlyList<LanguageOption> OcrModelLanguages { get; } =
        SourceLanguages.Where(language => !language.TranslationCode.Equals("auto", StringComparison.OrdinalIgnoreCase)).ToArray();

    public static LanguageOption FindSource(string code)
    {
        return SourceLanguages.FirstOrDefault(item => item.TranslationCode.Equals(code, StringComparison.OrdinalIgnoreCase))
            ?? SourceLanguages[1];
    }

    public static LanguageOption FindTarget(string code)
    {
        return TargetLanguages.FirstOrDefault(item => item.TranslationCode.Equals(code, StringComparison.OrdinalIgnoreCase))
            ?? TargetLanguages[0];
    }

    public static string ToTesseractCode(string translationCode)
    {
        return SourceLanguages.FirstOrDefault(item => item.TranslationCode.Equals(translationCode, StringComparison.OrdinalIgnoreCase))?.TesseractCode
            ?? "eng";
    }
}
