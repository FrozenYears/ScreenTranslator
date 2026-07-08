using System.Drawing;

namespace ScreenTranslator.App.Models;

public sealed record ScreenRegion(int X, int Y, int Width, int Height)
{
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public Rectangle ToRectangle() => new(X, Y, Width, Height);
}
