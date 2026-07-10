using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Ocr;

public sealed class VisionLanguageOcrProvider : IOcrProvider
{
    public static string LastCapturePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ScreenTranslator",
        "debug",
        "last-vision-ocr.png");

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private readonly VisionOcrProviderConfig _config;

    public VisionLanguageOcrProvider(VisionOcrProviderConfig config)
    {
        _config = config;
    }

    public string Name => "vision";

    public async Task<OcrResult> RecognizeAsync(Bitmap bitmap, string sourceLanguage, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_config.Endpoint) || string.IsNullOrWhiteSpace(_config.Model))
        {
            return new OcrResult("视觉 OCR 未配置 Endpoint/Model。请在设置中填写视觉模型接口，或切换 OCR provider。", 0);
        }

        var payload = JsonSerializer.Serialize(new
        {
            model = _config.Model.Trim(),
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
                            text = BuildPrompt(sourceLanguage)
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
            max_tokens = 1000
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, NormalizeEndpoint(_config.Endpoint))
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrWhiteSpace(_config.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.ApiKey.Trim());
        }

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        var text = ParseResponse(responseBody);
        return new OcrResult(text, string.IsNullOrWhiteSpace(text) ? 0 : 1);
    }

    private string BuildPrompt(string sourceLanguage)
    {
        var prompt = string.IsNullOrWhiteSpace(_config.Prompt)
            ? VisionOcrProviderConfig.DefaultPrompt
            : _config.Prompt.Trim();

        var language = string.IsNullOrWhiteSpace(sourceLanguage) ? "auto" : sourceLanguage.Trim();
        return $"{prompt}\n\n源语言设置：{language}\n{BuildLanguageInstruction(language)}";
    }

    private static string BuildLanguageInstruction(string language)
    {
        var normalized = language.Trim();
        var languageRule = normalized.ToLowerInvariant() switch
        {
            "ko" or "kor" => "源语言是韩语。请优先提取韩文/Hangul 正文；忽略中文、英文或其他语言的网页标签、按钮、菜单、功能名称和翻译工具 UI 文案，除非它们明显属于同一条聊天正文。",
            "zh" or "zh-cn" or "chi_sim" => "源语言是简体中文。请优先提取简体中文正文；忽略其他语言的网页标签、按钮、菜单、功能名称和翻译工具 UI 文案，除非它们明显属于同一条聊天正文。",
            "zh-tw" or "chi_tra" => "源语言是繁体中文。请优先提取繁体中文正文；忽略其他语言的网页标签、按钮、菜单、功能名称和翻译工具 UI 文案，除非它们明显属于同一条聊天正文。",
            "ja" or "jpn" => "源语言是日语。请优先提取日文正文；忽略其他语言的网页标签、按钮、菜单、功能名称和翻译工具 UI 文案，除非它们明显属于同一条聊天正文。",
            "en" or "eng" => "源语言是英语。请优先提取英文正文；忽略其他语言的网页标签、按钮、菜单、功能名称和翻译工具 UI 文案，除非它们明显属于同一条聊天正文。",
            _ => "源语言未明确时，请优先提取图片中面积最大、位置最接近正文/聊天区域的连续文本；不要提取小字号菜单、导航、按钮、标签或功能名称。"
        };

        return $"额外硬性规则：{languageRule}最终输出只能是 OCR 文本本身，不要添加“OCR结果：”“识别文字：”等前缀。";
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
            // 调试截图写入失败不能影响 OCR 流程。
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
            return $"视觉 OCR 调用失败：{message}";
        }

        if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
        {
            return "视觉 OCR 返回格式异常。";
        }

        var choice = choices[0];
        if (!choice.TryGetProperty("message", out var messageElement))
        {
            return "视觉 OCR 返回格式异常。";
        }

        if (messageElement.TryGetProperty("content", out var content))
        {
            return ExtractContentText(content).Trim();
        }

        return "视觉 OCR 返回格式异常。";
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
