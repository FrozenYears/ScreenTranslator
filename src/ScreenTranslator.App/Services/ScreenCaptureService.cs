using System.Drawing;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Services;

public sealed class ScreenCaptureService
{
    public Bitmap Capture(ScreenRegion region)
    {
        var bitmap = new Bitmap(region.Width, region.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(region.X, region.Y, 0, 0, bitmap.Size, CopyPixelOperation.SourceCopy);
        return bitmap;
    }
}
