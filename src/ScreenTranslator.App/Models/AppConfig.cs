namespace ScreenTranslator.App.Models;

public sealed class AppConfig
{
    public ScreenRegion? OcrRegion { get; set; }

    public ScreenRegion? OverlayRegion { get; set; }

    public string SourceLanguage { get; set; } = "ko";

    public string TargetLanguage { get; set; } = "zh";

    public string ProcessingMode { get; set; } = "ocrThenTranslate";

    public string OcrProvider { get; set; } = "tesseract";

    public string TranslationProvider { get; set; } = "tencent";

    public bool ShowOcrText { get; set; } = true;

    public HotkeyConfig Hotkeys { get; set; } = new();

    public ProviderConfig Providers { get; set; } = new();
}
