using System.Drawing;
using System.IO;
using Tesseract;
using TesseractOCRResult = ScreenTranslator.App.Models.OcrResult;

namespace ScreenTranslator.App.Providers.Ocr;

public sealed class TesseractOcrProvider : IOcrProvider
{
    public string Name => "tesseract";

    public Task<TesseractOCRResult> RecognizeAsync(Bitmap bitmap, string sourceLanguage, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var tessdataPath = Path.Combine(AppContext.BaseDirectory, "tessdata");
        var language = ResolveLanguage(sourceLanguage);
        var trainedDataPath = Path.Combine(tessdataPath, $"{language}.traineddata");

        if (!File.Exists(trainedDataPath))
        {
            return Task.FromResult(new TesseractOCRResult(
                $"缺少 Tesseract 语言模型：{language}.traineddata。请运行 scripts\\download-tessdata.ps1 后重新打包，或切换 OCR provider。",
                0));
        }

        using var engine = new TesseractEngine(tessdataPath, language, EngineMode.LstmOnly);
        engine.DefaultPageSegMode = PageSegMode.SingleBlock;
        using var pix = PixConverter.ToPix(bitmap);
        using var page = engine.Process(pix);
        return Task.FromResult(new TesseractOCRResult(page.GetText().Trim(), page.GetMeanConfidence()));
    }

    private static string ResolveLanguage(string sourceLanguage)
    {
        if (string.IsNullOrWhiteSpace(sourceLanguage) || sourceLanguage.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return "eng";
        }

        return sourceLanguage switch
        {
            "ko" => "kor",
            "en" => "eng",
            "zh" => "chi_sim",
            "zh-CN" => "chi_sim",
            "zh-TW" => "chi_tra",
            "ja" => "jpn",
            "fr" => "fra",
            "de" => "deu",
            "es" => "spa",
            "ru" => "rus",
            _ => sourceLanguage
        };
    }
}
