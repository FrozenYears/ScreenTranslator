using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Views;

public partial class OverlayWindow : Window
{
    private const int GwlExstyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolwindow = 0x00000080;
    private const int WsExNoactivate = 0x08000000;

    public OverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => EnableClickThrough();
    }

    public void ApplyRegion(ScreenRegion region)
    {
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget is null)
        {
            Left = region.X;
            Top = region.Y;
            Width = region.Width;
            Height = region.Height;
            return;
        }

        var transform = source.CompositionTarget.TransformFromDevice;
        var topLeft = transform.Transform(new System.Windows.Point(region.X, region.Y));
        var bottomRight = transform.Transform(new System.Windows.Point(region.X + region.Width, region.Y + region.Height));
        Left = topLeft.X;
        Top = topLeft.Y;
        Width = Math.Abs(bottomRight.X - topLeft.X);
        Height = Math.Abs(bottomRight.Y - topLeft.Y);
    }

    public void SetText(string text)
    {
        TranslationText.Text = text;
    }

    public void ShowInactive()
    {
        Show();
        Topmost = false;
        Topmost = true;
    }

    private void EnableClickThrough()
    {
        var handle = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(handle, GwlExstyle);
        SetWindowLong(handle, GwlExstyle, style | WsExTransparent | WsExToolwindow | WsExNoactivate);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
