using System.Windows;
using System.Windows.Controls;
using ScreenTranslator.App.Models;
using ScreenTranslator.App.Services;

namespace ScreenTranslator.App.Views;

public partial class SettingsWindow : Window
{
    private readonly AppConfig _config;

    public SettingsWindow(AppConfig config, string configPath)
    {
        InitializeComponent();
        _config = config;

        SourceLanguageComboBox.ItemsSource = LanguageCatalog.SourceLanguages;
        TargetLanguageComboBox.ItemsSource = LanguageCatalog.TargetLanguages;
        OcrModelLanguageListBox.ItemsSource = LanguageCatalog.OcrModelLanguages;

        ConfigPathTextBox.Text = configPath;
        OcrModelPathTextBox.Text = OcrModelService.UserTessdataPath;
        SelectOcrRegionTextBox.Text = config.Hotkeys.SelectOcrRegion;
        SelectOverlayRegionTextBox.Text = config.Hotkeys.SelectOverlayRegion;
        TranslateTextBox.Text = config.Hotkeys.Translate;
        ToggleOverlayTextBox.Text = config.Hotkeys.ToggleOverlay;
        SourceLanguageComboBox.SelectedItem = LanguageCatalog.FindSource(config.SourceLanguage);
        TargetLanguageComboBox.SelectedItem = LanguageCatalog.FindTarget(config.TargetLanguage);
        SelectDefaultOcrModels();
        SelectOcrProvider(config.OcrProvider);
        ShowOcrTextCheckBox.IsChecked = config.ShowOcrText;
        VisionOcrEndpointTextBox.Text = config.Providers.VisionOcr.Endpoint;
        VisionOcrApiKeyBox.Password = config.Providers.VisionOcr.ApiKey;
        VisionOcrModelTextBox.Text = config.Providers.VisionOcr.Model;
        VisionOcrPromptTextBox.Text = string.IsNullOrWhiteSpace(config.Providers.VisionOcr.Prompt)
            ? VisionOcrProviderConfig.DefaultPrompt
            : config.Providers.VisionOcr.Prompt;
        TranslationProviderTextBox.Text = config.TranslationProvider;
        TencentSecretIdTextBox.Text = config.Providers.Tencent.SecretId;
        TencentSecretKeyBox.Password = config.Providers.Tencent.SecretKey;
        TencentRegionTextBox.Text = config.Providers.Tencent.Region;
        RefreshOcrModelStatus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _config.Hotkeys.SelectOcrRegion = SelectOcrRegionTextBox.Text.Trim();
        _config.Hotkeys.SelectOverlayRegion = SelectOverlayRegionTextBox.Text.Trim();
        _config.Hotkeys.Translate = TranslateTextBox.Text.Trim();
        _config.Hotkeys.ToggleOverlay = ToggleOverlayTextBox.Text.Trim();
        _config.SourceLanguage = ((LanguageOption)SourceLanguageComboBox.SelectedItem).TranslationCode;
        _config.TargetLanguage = ((LanguageOption)TargetLanguageComboBox.SelectedItem).TranslationCode;
        _config.OcrProvider = ((ComboBoxItem)OcrProviderComboBox.SelectedItem).Content?.ToString() ?? "tesseract";
        _config.ShowOcrText = ShowOcrTextCheckBox.IsChecked == true;
        _config.Providers.VisionOcr.Endpoint = VisionOcrEndpointTextBox.Text.Trim();
        _config.Providers.VisionOcr.ApiKey = VisionOcrApiKeyBox.Password.Trim();
        _config.Providers.VisionOcr.Model = VisionOcrModelTextBox.Text.Trim();
        _config.Providers.VisionOcr.Prompt = string.IsNullOrWhiteSpace(VisionOcrPromptTextBox.Text)
            ? VisionOcrProviderConfig.DefaultPrompt
            : VisionOcrPromptTextBox.Text.Trim();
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

    private async void DownloadOcrModelsButton_Click(object sender, RoutedEventArgs e)
    {
        var languages = OcrModelLanguageListBox.SelectedItems
            .OfType<LanguageOption>()
            .Select(item => item.TesseractCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (languages.Length == 0)
        {
            OcrModelStatusTextBlock.Text = "请先选择至少一个 OCR 模型。";
            return;
        }

        DownloadOcrModelsButton.IsEnabled = false;

        try
        {
            var progress = new Progress<string>(message => OcrModelStatusTextBlock.Text = message);
            await OcrModelService.DownloadModelsAsync(languages, progress, CancellationToken.None);
        }
        catch (Exception ex)
        {
            OcrModelStatusTextBlock.Text = $"下载失败：{ex.Message}";
        }
        finally
        {
            DownloadOcrModelsButton.IsEnabled = true;
            RefreshOcrModelStatus();
        }
    }

    private void SelectDefaultOcrModels()
    {
        foreach (var item in OcrModelLanguageListBox.Items.OfType<LanguageOption>())
        {
            if (OcrModelService.DefaultLanguages.Contains(item.TesseractCode, StringComparer.OrdinalIgnoreCase))
            {
                OcrModelLanguageListBox.SelectedItems.Add(item);
            }
        }
    }

    private void SelectOcrProvider(string provider)
    {
        foreach (var item in OcrProviderComboBox.Items.OfType<ComboBoxItem>())
        {
            if (string.Equals(item.Content?.ToString(), provider, StringComparison.OrdinalIgnoreCase))
            {
                OcrProviderComboBox.SelectedItem = item;
                return;
            }
        }

        OcrProviderComboBox.SelectedIndex = 0;
    }

    private void RefreshOcrModelStatus()
    {
        var installed = LanguageCatalog.OcrModelLanguages
            .Where(item => OcrModelService.HasModel(item.TesseractCode))
            .Select(item => item.DisplayName)
            .ToArray();

        OcrModelStatusTextBlock.Text = installed.Length == 0
            ? "尚未检测到 OCR 模型。首次使用 Tesseract OCR 前请下载。"
            : $"已安装：{string.Join("、", installed)}";
    }
}
