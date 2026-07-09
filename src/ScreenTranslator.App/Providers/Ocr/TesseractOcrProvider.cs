using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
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
                $"缺少 Tesseract OCR 模型：{language}。请在设置中下载对应模型，或切换 OCR provider。",
                0));
        }

        using var processedBitmap = PreprocessForGameChat(bitmap);
        using var engine = new TesseractEngine(tessdataPath, language, EngineMode.LstmOnly);
        engine.DefaultPageSegMode = PageSegMode.SparseText;
        engine.SetVariable("preserve_interword_spaces", "1");
        using var pix = PixConverter.ToPix(processedBitmap);
        using var page = engine.Process(pix);
        return Task.FromResult(new TesseractOCRResult(page.GetText().Trim(), page.GetMeanConfidence()));
    }

    private static string ResolveLanguage(string sourceLanguage)
    {
        if (string.IsNullOrWhiteSpace(sourceLanguage) || sourceLanguage.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return "eng+kor";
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

    private static Bitmap PreprocessForGameChat(Bitmap source)
    {
        const int scale = 3;
        var enlarged = new Bitmap(source.Width * scale, source.Height * scale, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(enlarged))
        {
            graphics.Clear(Color.White);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.None;
            graphics.DrawImage(source, 0, 0, enlarged.Width, enlarged.Height);
        }

        var histogram = new int[256];
        long total = 0;
        for (var y = 0; y < enlarged.Height; y++)
        {
            for (var x = 0; x < enlarged.Width; x++)
            {
                var color = enlarged.GetPixel(x, y);
                var luminance = GetLuminance(color);
                histogram[luminance]++;
                total += luminance;
            }
        }

        var average = total / (double)(enlarged.Width * enlarged.Height);
        var threshold = CalculateOtsuThreshold(histogram, enlarged.Width * enlarged.Height);
        var brightTextOnDarkBackground = average < 128;
        if (brightTextOnDarkBackground)
        {
            threshold = Math.Max(threshold, 150);
        }
        else
        {
            threshold = Math.Min(threshold, 170);
        }

        var output = new Bitmap(enlarged.Width, enlarged.Height, PixelFormat.Format24bppRgb);
        for (var y = 0; y < enlarged.Height; y++)
        {
            for (var x = 0; x < enlarged.Width; x++)
            {
                var luminance = GetLuminance(enlarged.GetPixel(x, y));
                var isText = brightTextOnDarkBackground
                    ? luminance >= threshold
                    : luminance <= threshold;
                output.SetPixel(x, y, isText ? Color.Black : Color.White);
            }
        }

        enlarged.Dispose();
        return output;
    }

    private static int GetLuminance(Color color)
    {
        return Math.Clamp((int)((color.R * 0.299) + (color.G * 0.587) + (color.B * 0.114)), 0, 255);
    }

    private static int CalculateOtsuThreshold(int[] histogram, int totalPixels)
    {
        var sum = 0.0;
        for (var i = 0; i < histogram.Length; i++)
        {
            sum += i * histogram[i];
        }

        var backgroundWeight = 0;
        var backgroundSum = 0.0;
        var maxVariance = 0.0;
        var threshold = 128;

        for (var i = 0; i < histogram.Length; i++)
        {
            backgroundWeight += histogram[i];
            if (backgroundWeight == 0)
            {
                continue;
            }

            var foregroundWeight = totalPixels - backgroundWeight;
            if (foregroundWeight == 0)
            {
                break;
            }

            backgroundSum += i * histogram[i];
            var backgroundMean = backgroundSum / backgroundWeight;
            var foregroundMean = (sum - backgroundSum) / foregroundWeight;
            var variance = backgroundWeight * foregroundWeight * Math.Pow(backgroundMean - foregroundMean, 2);

            if (variance > maxVariance)
            {
                maxVariance = variance;
                threshold = i;
            }
        }

        return threshold;
    }
}
