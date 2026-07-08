using System.Drawing;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Ocr;

public sealed class PlaceholderOcrProvider : IOcrProvider
{
    public string Name => "placeholder";

    public Task<OcrResult> RecognizeAsync(Bitmap bitmap, string sourceLanguage, CancellationToken cancellationToken)
    {
        const string message = "OCR provider 尚未接入；当前已完成截图、热键和浮层流程。";
        return Task.FromResult(new OcrResult(message, 0));
    }
}
