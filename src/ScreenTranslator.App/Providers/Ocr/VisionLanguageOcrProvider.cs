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
        return $"{prompt}\n\n源语言设置：{language}";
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
        return $"data:image/png;base64,{Convert.ToBase64String(stream.ToArray())}";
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
