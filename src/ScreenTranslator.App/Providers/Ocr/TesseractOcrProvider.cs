using System.Drawing;
using System.IO;
using Tesseract;
using ScreenTranslator.App.Services;
using TesseractOCRResult = ScreenTranslator.App.Models.OcrResult;

namespace ScreenTranslator.App.Providers.Ocr;

public sealed class TesseractOcrProvider : IOcrProvider
{
    public string Name => "tesseract";

    public Task<TesseractOCRResult> RecognizeAsync(Bitmap bitmap, string sourceLanguage, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var language = ResolveLanguage(sourceLanguage);
        var tessdataPath = OcrModelService.FindTessdataPath(language);

        if (tessdataPath is null)
        {
            return Task.FromResult(new TesseractOCRResult(
                $"缺少 Tesseract OCR 模型：{language}。请在设置中点击“下载默认模型”，或切换 OCR provider。",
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
            return "eng+kor+chi_sim";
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
