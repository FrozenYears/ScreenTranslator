using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using ScreenTranslator.App.Models;
using AppOcrResult = ScreenTranslator.App.Models.OcrResult;

namespace ScreenTranslator.App.Providers.Ocr;

public sealed class WindowsOcrProvider : IOcrProvider
{
    public string Name => "windows";

    public async Task<AppOcrResult> RecognizeAsync(Bitmap bitmap, string sourceLanguage, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var engine = CreateEngine(sourceLanguage);
        if (engine is null)
        {
            var language = string.IsNullOrWhiteSpace(sourceLanguage) ? "auto" : sourceLanguage;
            return new AppOcrResult($"当前系统不可用 Windows OCR 语言：{language}。请安装对应 Windows 语言/OCR 功能，或切换 OCR provider。", 0);
        }

        using var randomAccessStream = await CreateRandomAccessStreamAsync(bitmap);
        var decoder = await BitmapDecoder.CreateAsync(randomAccessStream);
        var softwareBitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        var result = await engine.RecognizeAsync(softwareBitmap);
        var text = string.Join(Environment.NewLine, result.Lines.Select(line => line.Text));
        return new AppOcrResult(text, string.IsNullOrWhiteSpace(text) ? 0 : 1);
    }

    private static OcrEngine? CreateEngine(string sourceLanguage)
    {
        if (string.IsNullOrWhiteSpace(sourceLanguage) || sourceLanguage.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return OcrEngine.TryCreateFromUserProfileLanguages();
        }

        try
        {
            return OcrEngine.TryCreateFromLanguage(new Language(sourceLanguage));
        }
        catch
        {
            return null;
        }
    }

    private static async Task<IRandomAccessStream> CreateRandomAccessStreamAsync(Bitmap bitmap)
    {
        using var memoryStream = new MemoryStream();
        bitmap.Save(memoryStream, ImageFormat.Png);
        var bytes = memoryStream.ToArray();

        var randomAccessStream = new InMemoryRandomAccessStream();
        using var writer = new DataWriter(randomAccessStream);
        writer.WriteBytes(bytes);
        await writer.StoreAsync();
        await writer.FlushAsync();
        randomAccessStream.Seek(0);
        return randomAccessStream;
    }
}
