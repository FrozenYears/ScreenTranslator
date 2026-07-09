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

    public static string AppTessdataPath { get; } = Path.Combine(AppContext.BaseDirectory, "tessdata");

    public static bool HasDefaultModels()
    {
        return DefaultLanguages.All(language => File.Exists(Path.Combine(UserTessdataPath, $"{language}.traineddata"))
            || File.Exists(Path.Combine(AppTessdataPath, $"{language}.traineddata")));
    }

    public static string? FindTessdataPath(string language)
    {
        var languages = language.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (languages.Length == 0)
        {
            return null;
        }

        if (languages.All(item => File.Exists(Path.Combine(UserTessdataPath, $"{item}.traineddata"))))
        {
            return UserTessdataPath;
        }

        if (languages.All(item => File.Exists(Path.Combine(AppTessdataPath, $"{item}.traineddata"))))
        {
            return AppTessdataPath;
        }

        return null;
    }

    public static async Task DownloadDefaultModelsAsync(IProgress<string>? progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(UserTessdataPath);

        foreach (var language in DefaultLanguages)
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

        progress?.Report("默认 OCR 模型已就绪。");
    }
}
