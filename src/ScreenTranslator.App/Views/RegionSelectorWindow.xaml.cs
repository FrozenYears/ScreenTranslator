using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ScreenTranslator.App.Models;
using WpfPoint = System.Windows.Point;

namespace ScreenTranslator.App.Views;

public partial class RegionSelectorWindow : Window
{
    private WpfPoint? _start;

    private RegionSelectorWindow(string hint)
    {
        InitializeComponent();
        HintText.Text = $"{hint}，按 Esc 取消";
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
    }

    public ScreenRegion? SelectedRegion { get; private set; }

    public static bool TrySelectRegion(string hint, out ScreenRegion region)
    {
        var window = new RegionSelectorWindow(hint);
        var result = window.ShowDialog();
        region = window.SelectedRegion ?? new ScreenRegion(0, 0, 0, 0);
        return result == true && !region.IsEmpty;
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        _start = e.GetPosition(this);
        SelectionRectangle.Visibility = Visibility.Visible;
        CaptureMouse();
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_start is null)
        {
            return;
        }

        var current = e.GetPosition(this);
        UpdateSelection(_start.Value, current);
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (_start is null)
        {
            return;
        }

        ReleaseMouseCapture();
        var end = e.GetPosition(this);
        SelectedRegion = CreateRegion(_start.Value, end);
        DialogResult = !SelectedRegion.IsEmpty;
        Close();
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }

    private void UpdateSelection(WpfPoint start, WpfPoint end)
    {
        var left = Math.Min(start.X, end.X);
        var top = Math.Min(start.Y, end.Y);
        var width = Math.Abs(end.X - start.X);
        var height = Math.Abs(end.Y - start.Y);

        Canvas.SetLeft(SelectionRectangle, left);
        Canvas.SetTop(SelectionRectangle, top);
        SelectionRectangle.Width = width;
        SelectionRectangle.Height = height;
    }

    private ScreenRegion CreateRegion(WpfPoint start, WpfPoint end)
    {
        var first = PointToScreen(start);
        var second = PointToScreen(end);
        var left = (int)Math.Round(Math.Min(first.X, second.X));
        var top = (int)Math.Round(Math.Min(first.Y, second.Y));
        var width = (int)Math.Round(Math.Abs(second.X - first.X));
        var height = (int)Math.Round(Math.Abs(second.Y - first.Y));
        return new ScreenRegion(left, top, width, height);
    }
}
