namespace ScreenTranslator.App.Models;

public sealed class ProviderConfig
{
    public TencentProviderConfig Tencent { get; set; } = new();

    public OpenAiCompatibleProviderConfig OpenAiCompatible { get; set; } = new();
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
