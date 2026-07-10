namespace ScreenTranslator.App.Models;

public sealed class ProviderConfig
{
    public TencentProviderConfig Tencent { get; set; } = new();

    public OpenAiCompatibleProviderConfig OpenAiCompatible { get; set; } = new();

    public VisionOcrProviderConfig VisionOcr { get; set; } = new();
}

public sealed class TencentProviderConfig
{
    public string SecretId { get; set; } = "";

    public string SecretKey { get; set; } = "";

    public string Region { get; set; } = "ap-guangzhou";
}

public sealed class OpenAiCompatibleProviderConfig
{
    public string Endpoint { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public string Model { get; set; } = "";
}

public sealed class VisionOcrProviderConfig
{
    public const string DefaultPrompt =
        "你是用于游戏聊天截图的 OCR 引擎。请只提取图片中可见的聊天文字，不要翻译，不要解释。保留原语言、换行和玩家名称/标点。忽略背景、图标、UI 装饰和水印。若没有可读文字，只返回空字符串。";

    public string Endpoint { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public string Model { get; set; } = "";

    public string Prompt { get; set; } = DefaultPrompt;
}
