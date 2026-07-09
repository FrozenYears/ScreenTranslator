using System.Reflection;
using WinForms = System.Windows.Forms;

namespace ScreenTranslator.App.Services;

public sealed class TrayIconService : IDisposable
{
    private const string IconResourceName = "ScreenTranslator.App.assets.app.ico";
    private readonly AppController _controller;
    private readonly WinForms.NotifyIcon _notifyIcon;
    private bool _disposed;

    public TrayIconService(AppController controller)
    {
        _controller = controller;
        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "ScreenTranslator",
            ContextMenuStrip = BuildContextMenu()
        };

        _notifyIcon.DoubleClick += (_, _) => _controller.ShowSettings();
    }

    public void Show()
    {
        _notifyIcon.Visible = true;
        _notifyIcon.ShowBalloonTip(
            3000,
            "ScreenTranslator 已启动",
            "右键托盘图标进入设置；首次使用 Tesseract OCR 请下载模型。",
            WinForms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _disposed = true;
    }

    private static System.Drawing.Icon LoadIcon()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(IconResourceName);
        if (stream is null)
        {
            return System.Drawing.SystemIcons.Application;
        }

        using var icon = new System.Drawing.Icon(stream);
        return (System.Drawing.Icon)icon.Clone();
    }

    private WinForms.ContextMenuStrip BuildContextMenu()
    {
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("设置", null, (_, _) => _controller.ShowSettings());
        menu.Items.Add("设置待翻译区域", null, (_, _) => _controller.SelectOcrRegion());
        menu.Items.Add("设置翻译显示区域", null, (_, _) => _controller.SelectOverlayRegion());
        menu.Items.Add("开始/刷新翻译", null, (_, _) => _ = _controller.TranslateAsync());
        menu.Items.Add("显示/隐藏翻译结果", null, (_, _) => _controller.ToggleOverlay());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => _controller.Exit());
        return menu;
    }
}
