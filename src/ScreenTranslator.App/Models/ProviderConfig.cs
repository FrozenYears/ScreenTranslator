namespace ScreenTranslator.App.Models;

public sealed class ProviderConfig
{
    public TencentProviderConfig Tencent { get; set; } = new();

    public OpenAiCompatibleProviderConfig OpenAiCompatible { get; set; } = new();

    public VisionOcrProviderConfig VisionOcr { get; set; } = new();

    public VisionTranslationProviderConfig VisionTranslation { get; set; } = new();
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
        "你是用于游戏聊天截图的 OCR 引擎。请只提取图片中可见的聊天正文，不要翻译，不要解释。优先提取大字号、正文区域、聊天区域里的连续句子；忽略网页/软件界面的菜单、按钮、标签、标题栏、导航文字、图标、UI 装饰和水印。保留原语言、换行和玩家名称/标点。若没有可读正文，只返回空字符串。";

    public string Endpoint { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public string Model { get; set; } = "";

    public string Prompt { get; set; } = DefaultPrompt;
}

public sealed class VisionTranslationProviderConfig
{
    public const string DefaultPrompt =
        "你是用于游戏聊天截图的识别和翻译引擎。请先读取图片中的聊天正文，再翻译为目标语言。只输出译文，不要解释，不要输出 OCR 原文，不要添加“译文：”等前缀。忽略网页/软件界面的菜单、按钮、标签、标题栏、导航文字、图标、UI 装饰和水印。若没有可读聊天正文，只返回空字符串。";

    public string Endpoint { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public string Model { get; set; } = "";

    public string Prompt { get; set; } = DefaultPrompt;
}
