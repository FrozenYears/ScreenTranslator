using System.IO;
using System.Net.Http;

namespace ScreenTranslator.App.Services;

public static class OcrModelService
{
    private const string ModelBaseUrl = "https://github.com/tesseract-ocr/tessdata_fast/raw/main";
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(60)
    };

    public static IReadOnlyList<string> DefaultLanguages { get; } = ["eng", "kor", "chi_sim"];

    public static string UserTessdataPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ScreenTranslator",
        "tessdata");

    public static string? FindTessdataPath(string language)
    {
        var languages = language.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (languages.Length == 0)
        {
            return null;
        }

        return languages.All(HasModel) ? UserTessdataPath : null;
    }

    public static bool HasModel(string language)
    {
        return File.Exists(Path.Combine(UserTessdataPath, $"{language}.traineddata"));
    }

    public static bool HasModels(IEnumerable<string> languages)
    {
        return languages.All(HasModel);
    }

    public static async Task DownloadModelsAsync(
        IEnumerable<string> languages,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(UserTessdataPath);

        foreach (var language in languages.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var target = Path.Combine(UserTessdataPath, $"{language}.traineddata");
            if (File.Exists(target))
            {
                progress?.Report($"已存在：{language}.traineddata");
                continue;
            }

            progress?.Report($"正在下载：{language}.traineddata");
            var url = $"{ModelBaseUrl}/{language}.traineddata";
            var bytes = await HttpClient.GetByteArrayAsync(url, cancellationToken);
            await File.WriteAllBytesAsync(target, bytes, cancellationToken);
        }

        progress?.Report("所选 OCR 模型已就绪。");
    }
}
