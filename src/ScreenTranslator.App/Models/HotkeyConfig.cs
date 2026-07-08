namespace ScreenTranslator.App.Models;

public sealed class HotkeyConfig
{
    public string SelectOcrRegion { get; set; } = "Ctrl+Alt+1";

    public string SelectOverlayRegion { get; set; } = "Ctrl+Alt+2";

    public string Translate { get; set; } = "Ctrl+Alt+T";

    public string ToggleOverlay { get; set; } = "Ctrl+Alt+H";
}
