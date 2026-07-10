using ScreenTranslator.App.Models;
using ScreenTranslator.App.Providers.Ocr;
using ScreenTranslator.App.Providers.Translation;
using ScreenTranslator.App.Views;

namespace ScreenTranslator.App.Services;

public sealed class AppController : IDisposable
{
    private readonly AppConfig _config;
    private readonly ConfigurationService _configurationService;
    private readonly HotkeyService _hotkeyService;
    private readonly ScreenCaptureService _screenCaptureService;
    private readonly OverlayWindow _overlayWindow;
    private TrayIconService? _trayIconService;
    private bool _disposed;

    public AppController(
        AppConfig config,
        ConfigurationService configurationService,
        HotkeyService hotkeyService,
        ScreenCaptureService screenCaptureService,
        OverlayWindow overlayWindow)
    {
        _config = config;
        _configurationService = configurationService;
        _hotkeyService = hotkeyService;
        _screenCaptureService = screenCaptureService;
        _overlayWindow = overlayWindow;
    }

    public void Start()
    {
        _trayIconService = new TrayIconService(this);
        _trayIconService.Show();
        RegisterHotkeys();
    }

    public void ShowSettings()
    {
        var settingsWindow = new SettingsWindow(_config, _configurationService.ConfigPath);
        if (settingsWindow.ShowDialog() == true)
        {
            _configurationService.Save(_config);
            RegisterHotkeys();
        }
    }

    public void SelectOcrRegion()
    {
        if (RegionSelectorWindow.TrySelectRegion("框选需要识别的聊天区域", out var region))
        {
            _config.OcrRegion = region;
            _configurationService.Save(_config);
        }
    }

    public void SelectOverlayRegion()
    {
        if (RegionSelectorWindow.TrySelectRegion("框选翻译结果显示区域", out var region))
        {
            _config.OverlayRegion = region;
            _configurationService.Save(_config);
            _overlayWindow.ApplyRegion(region);
        }
    }

    public async Task TranslateAsync()
    {
        if (_config.OcrRegion is null || _config.OcrRegion.IsEmpty)
        {
            ShowMessage("请先设置待翻译区域。");
            return;
        }

        if (_config.OverlayRegion is not null)
        {
            _overlayWindow.ApplyRegion(_config.OverlayRegion);
        }

        try
        {
            using var bitmap = _screenCaptureService.Capture(_config.OcrRegion);
            if (_config.ProcessingMode.Equals("visionTranslate", StringComparison.OrdinalIgnoreCase))
            {
                await TranslateImageWithVisionModelAsync(bitmap);
                return;
            }

            var ocrProvider = CreateOcrProvider();
            var ocrResult = await ocrProvider.RecognizeAsync(bitmap, _config.SourceLanguage, CancellationToken.None);

            if (string.IsNullOrWhiteSpace(ocrResult.Text))
            {
                ShowMessage(GetEmptyOcrMessage(ocrProvider));
                return;
            }

            var translationProvider = CreateTranslationProvider();
            var translation = await translationProvider.TranslateAsync(
                ocrResult.Text,
                _config.SourceLanguage,
                _config.TargetLanguage,
                CancellationToken.None);

            ShowMessage(FormatTranslationResult(translation.Text, ocrResult));
        }
        catch (Exception ex)
        {
            ErrorLogService.Write(ex);
            ShowMessage($"翻译失败：{GetUsefulErrorMessage(ex)}");
        }
    }

    private async Task TranslateImageWithVisionModelAsync(System.Drawing.Bitmap bitmap)
    {
        var provider = new VisionLanguageTranslationProvider(
            _config.Providers.VisionTranslation,
            _config.Providers.VisionOcr);
        var translation = await provider.TranslateImageAsync(
            bitmap,
            _config.SourceLanguage,
            _config.TargetLanguage,
            CancellationToken.None);

        if (string.IsNullOrWhiteSpace(translation.Text))
        {
            ShowMessage($"未识别到文本。已保存大语言模型输入图片：{VisionLanguageTranslationProvider.LastCapturePath}");
            return;
        }

        ShowMessage(translation.Text);
    }

    public void ToggleOverlay()
    {
        if (_overlayWindow.IsVisible)
        {
            _overlayWindow.Hide();
        }
        else
        {
            _overlayWindow.ShowInactive();
        }
    }

    public void Exit()
    {
        System.Windows.Application.Current.Shutdown();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _trayIconService?.Dispose();
        _hotkeyService.Dispose();
        _overlayWindow.Close();
        _disposed = true;
    }

    private IOcrProvider CreateOcrProvider()
    {
        if (_config.OcrProvider.Equals("windows", StringComparison.OrdinalIgnoreCase))
        {
            return new WindowsOcrProvider();
        }

        if (_config.OcrProvider.Equals("vision", StringComparison.OrdinalIgnoreCase))
        {
            return new VisionLanguageOcrProvider(_config.Providers.VisionOcr);
        }

        return new TesseractOcrProvider();
    }

    private ITranslationProvider CreateTranslationProvider()
    {
        return _config.TranslationProvider.Equals("tencent", StringComparison.OrdinalIgnoreCase)
            ? new TencentTranslationProvider(_config.Providers.Tencent)
            : new EchoTranslationProvider();
    }

    private void RegisterHotkeys()
    {
        _hotkeyService.Clear();
        _hotkeyService.Register(HotkeyAction.SelectOcrRegion, _config.Hotkeys.SelectOcrRegion, SelectOcrRegion);
        _hotkeyService.Register(HotkeyAction.SelectOverlayRegion, _config.Hotkeys.SelectOverlayRegion, SelectOverlayRegion);
        _hotkeyService.Register(HotkeyAction.Translate, _config.Hotkeys.Translate, () => _ = TranslateAsync());
        _hotkeyService.Register(HotkeyAction.ToggleOverlay, _config.Hotkeys.ToggleOverlay, ToggleOverlay);
    }

    private void ShowMessage(string message)
    {
        if (_config.OverlayRegion is not null)
        {
            _overlayWindow.ApplyRegion(_config.OverlayRegion);
        }

        _overlayWindow.SetText(message);
        _overlayWindow.ShowInactive();
    }

    private string FormatTranslationResult(string translation, OcrResult ocrResult)
    {
        if (!_config.ShowOcrText)
        {
            return translation;
        }

        return $"译文：{translation}\nOCR({ocrResult.Confidence:P0})：{ocrResult.Text}";
    }

    private static string GetUsefulErrorMessage(Exception exception)
    {
        var current = exception;
        while (current.InnerException is not null)
        {
            current = current.InnerException;
        }

        return current.Message;
    }

    private static string GetEmptyOcrMessage(IOcrProvider ocrProvider)
    {
        if (ocrProvider.Name.Equals("vision", StringComparison.OrdinalIgnoreCase))
        {
            return $"未识别到文本。已保存视觉 OCR 输入图片：{VisionLanguageOcrProvider.LastCapturePath}";
        }

        return "未识别到文本。";
    }
}
