using System.Windows;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Views;

public partial class SettingsWindow : Window
{
    private readonly AppConfig _config;

    public SettingsWindow(AppConfig config, string configPath)
    {
        InitializeComponent();
        _config = config;

        ConfigPathTextBox.Text = configPath;
        SelectOcrRegionTextBox.Text = config.Hotkeys.SelectOcrRegion;
        SelectOverlayRegionTextBox.Text = config.Hotkeys.SelectOverlayRegion;
        TranslateTextBox.Text = config.Hotkeys.Translate;
        ToggleOverlayTextBox.Text = config.Hotkeys.ToggleOverlay;
        SourceLanguageTextBox.Text = config.SourceLanguage;
        TargetLanguageTextBox.Text = config.TargetLanguage;
        TranslationProviderTextBox.Text = config.TranslationProvider;
        TencentSecretIdTextBox.Text = config.Providers.Tencent.SecretId;
        TencentSecretKeyBox.Password = config.Providers.Tencent.SecretKey;
        TencentRegionTextBox.Text = config.Providers.Tencent.Region;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _config.Hotkeys.SelectOcrRegion = SelectOcrRegionTextBox.Text.Trim();
        _config.Hotkeys.SelectOverlayRegion = SelectOverlayRegionTextBox.Text.Trim();
        _config.Hotkeys.Translate = TranslateTextBox.Text.Trim();
        _config.Hotkeys.ToggleOverlay = ToggleOverlayTextBox.Text.Trim();
        _config.SourceLanguage = SourceLanguageTextBox.Text.Trim();
        _config.TargetLanguage = TargetLanguageTextBox.Text.Trim();
        _config.TranslationProvider = TranslationProviderTextBox.Text.Trim();
        _config.Providers.Tencent.SecretId = TencentSecretIdTextBox.Text.Trim();
        _config.Providers.Tencent.SecretKey = TencentSecretKeyBox.Password.Trim();
        _config.Providers.Tencent.Region = TencentRegionTextBox.Text.Trim();
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
