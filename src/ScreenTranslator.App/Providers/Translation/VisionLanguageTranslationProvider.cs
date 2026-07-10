using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Translation;

public sealed class VisionLanguageTranslationProvider
{
    public static string LastCapturePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ScreenTranslator",
        "debug",
        "last-vision-translation.png");

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private readonly VisionTranslationProviderConfig _config;
    private readonly VisionOcrProviderConfig _fallbackConfig;

    public VisionLanguageTranslationProvider(
        VisionTranslationProviderConfig config,
        VisionOcrProviderConfig fallbackConfig)
    {
        _config = config;
        _fallbackConfig = fallbackConfig;
    }

    public async Task<TranslationResult> TranslateImageAsync(
        Bitmap bitmap,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        var endpoint = GetEndpoint();
        var model = GetModel();
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(model))
        {
            return new TranslationResult("大语言模型识别并翻译未配置 Endpoint/Model。请在设置中填写视觉模型接口。");
        }

        var payload = JsonSerializer.Serialize(new
        {
            model,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new
                        {
                            type = "text",
                            text = BuildPrompt(sourceLanguage, targetLanguage)
                        },
                        new
                        {
                            type = "image_url",
                            image_url = new
                            {
                                url = CreatePngDataUrl(bitmap),
                                detail = "high"
                            }
                        }
                    }
                }
            },
            temperature = 0,
            max_tokens = 1200
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, NormalizeEndpoint(endpoint))
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        var apiKey = GetApiKey();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        return new TranslationResult(ParseResponse(responseBody));
    }

    private string BuildPrompt(string sourceLanguage, string targetLanguage)
    {
        var prompt = string.IsNullOrWhiteSpace(_config.Prompt)
            ? VisionTranslationProviderConfig.DefaultPrompt
            : _config.Prompt.Trim();

        var source = string.IsNullOrWhiteSpace(sourceLanguage) ? "auto" : sourceLanguage.Trim();
        var target = string.IsNullOrWhiteSpace(targetLanguage) ? "zh" : targetLanguage.Trim();
        return $"{prompt}\n\n源语言设置：{source}\n目标语言设置：{target}\n{BuildLanguageInstruction(source, target)}";
    }

    private string GetEndpoint()
    {
        return string.IsNullOrWhiteSpace(_config.Endpoint)
            ? _fallbackConfig.Endpoint.Trim()
            : _config.Endpoint.Trim();
    }

    private string GetApiKey()
    {
        return string.IsNullOrWhiteSpace(_config.ApiKey)
            ? _fallbackConfig.ApiKey.Trim()
            : _config.ApiKey.Trim();
    }

    private string GetModel()
    {
        return string.IsNullOrWhiteSpace(_config.Model)
            ? _fallbackConfig.Model.Trim()
            : _config.Model.Trim();
    }

    private static string BuildLanguageInstruction(string sourceLanguage, string targetLanguage)
    {
        var sourceRule = sourceLanguage.ToLowerInvariant() switch
        {
            "ko" or "kor" => "源语言是韩语。请优先读取韩文/Hangul 正文，忽略中文、英文或其他语言的界面文案。",
            "zh" or "zh-cn" or "chi_sim" => "源语言是简体中文。请优先读取简体中文正文，忽略其他语言的界面文案。",
            "zh-tw" or "chi_tra" => "源语言是繁体中文。请优先读取繁体中文正文，忽略其他语言的界面文案。",
            "ja" or "jpn" => "源语言是日语。请优先读取日文正文，忽略其他语言的界面文案。",
            "en" or "eng" => "源语言是英语。请优先读取英文正文，忽略其他语言的界面文案。",
            _ => "源语言未明确时，请优先读取图片中面积最大、位置最接近正文/聊天区域的连续文本。"
        };

        return $"额外硬性规则：{sourceRule}最终输出必须是 {targetLanguage} 译文文本本身，不要输出 OCR 原文、解释、Markdown 或前缀。";
    }

    private static Uri NormalizeEndpoint(string endpoint)
    {
        var value = endpoint.Trim().TrimEnd('/');
        if (!value.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            value = $"{value}/chat/completions";
        }

        return new Uri(value);
    }

    private static string CreatePngDataUrl(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        var bytes = stream.ToArray();
        SaveLastCapture(bytes);
        return $"data:image/png;base64,{Convert.ToBase64String(bytes)}";
    }

    private static void SaveLastCapture(byte[] bytes)
    {
        try
        {
            var directory = Path.GetDirectoryName(LastCapturePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(LastCapturePath, bytes);
        }
        catch
        {
            // 调试截图写入失败不能影响翻译流程。
        }
    }

    private static string ParseResponse(string responseBody)
    {
        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        if (root.TryGetProperty("error", out var error))
        {
            var message = error.TryGetProperty("message", out var errorMessage)
                ? errorMessage.GetString()
                : "未知错误";
            return $"大语言模型识别并翻译失败：{message}";
        }

        if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
        {
            return "大语言模型识别并翻译返回格式异常。";
        }

        var choice = choices[0];
        if (!choice.TryGetProperty("message", out var messageElement))
        {
            return "大语言模型识别并翻译返回格式异常。";
        }

        if (messageElement.TryGetProperty("content", out var content))
        {
            return ExtractContentText(content).Trim();
        }

        return "大语言模型识别并翻译返回格式异常。";
    }

    private static string ExtractContentText(JsonElement content)
    {
        if (content.ValueKind == JsonValueKind.String)
        {
            return content.GetString() ?? "";
        }

        if (content.ValueKind != JsonValueKind.Array)
        {
            return "";
        }

        var parts = content.EnumerateArray()
            .Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : null)
            .Where(text => !string.IsNullOrWhiteSpace(text));

        return string.Join(Environment.NewLine, parts);
    }
}
