using System.Windows;
using ScreenTranslator.App.Providers.Ocr;
using ScreenTranslator.App.Providers.Translation;
using ScreenTranslator.App.Services;
using ScreenTranslator.App.Views;

namespace ScreenTranslator.App;

public partial class App : System.Windows.Application
{
    private AppController? _controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var configurationService = new ConfigurationService();
        var config = configurationService.Load();
        var overlayWindow = new OverlayWindow();

        ITranslationProvider translationProvider = config.TranslationProvider.Equals("tencent", StringComparison.OrdinalIgnoreCase)
            ? new TencentTranslationProvider(config.Providers.Tencent)
            : new EchoTranslationProvider();

        _controller = new AppController(
            config,
            configurationService,
            new HotkeyService(),
            new ScreenCaptureService(),
            config.OcrProvider.Equals("windows", StringComparison.OrdinalIgnoreCase)
                ? new WindowsOcrProvider()
                : new TesseractOcrProvider(),
            translationProvider,
            overlayWindow);

        _controller.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        base.OnExit(e);
    }
}
