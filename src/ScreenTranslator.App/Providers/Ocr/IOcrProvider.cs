using System.Drawing;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Ocr;

public interface IOcrProvider
{
    string Name { get; }

    Task<OcrResult> RecognizeAsync(Bitmap bitmap, string sourceLanguage, CancellationToken cancellationToken);
}
