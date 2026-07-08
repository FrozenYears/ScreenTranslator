using System.Globalization;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ScreenTranslator.App.Models;

namespace ScreenTranslator.App.Providers.Translation;

public sealed class TencentTranslationProvider : ITranslationProvider
{
    private const string Host = "tmt.tencentcloudapi.com";
    private const string Endpoint = "https://tmt.tencentcloudapi.com";
    private const string Service = "tmt";
    private const string Action = "TextTranslate";
    private const string Version = "2018-03-21";
    private const string Algorithm = "TC3-HMAC-SHA256";
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    private readonly TencentProviderConfig _config;

    public TencentTranslationProvider(TencentProviderConfig config)
    {
        _config = config;
    }

    public string Name => "tencent";

    public async Task<TranslationResult> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_config.SecretId) || string.IsNullOrWhiteSpace(_config.SecretKey))
        {
            return new TranslationResult("腾讯云翻译未配置 SecretId/SecretKey。请在设置中填写 API 密钥，或切换翻译 provider。");
        }

        var payload = JsonSerializer.Serialize(new
        {
            SourceText = text,
            Source = NormalizeTencentLanguage(sourceLanguage),
            Target = NormalizeTencentLanguage(targetLanguage),
            ProjectId = 0
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        AddSignedHeaders(request, payload);

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseResponse(responseBody);
    }

    private void AddSignedHeaders(HttpRequestMessage request, string payload)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var date = DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var region = string.IsNullOrWhiteSpace(_config.Region) ? "ap-guangzhou" : _config.Region.Trim();

        var authorization = BuildAuthorization(payload, timestamp, date);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        request.Headers.TryAddWithoutValidation("Host", Host);
        request.Headers.TryAddWithoutValidation("X-TC-Action", Action);
        request.Headers.TryAddWithoutValidation("X-TC-Timestamp", timestamp.ToString(CultureInfo.InvariantCulture));
        request.Headers.TryAddWithoutValidation("X-TC-Version", Version);
        request.Headers.TryAddWithoutValidation("X-TC-Region", region);
    }

    private string BuildAuthorization(string payload, long timestamp, string date)
    {
        const string signedHeaders = "content-type;host;x-tc-action";
        var canonicalHeaders = $"content-type:application/json; charset=utf-8\nhost:{Host}\nx-tc-action:{Action.ToLowerInvariant()}\n";
        var hashedRequestPayload = Sha256Hex(payload);
        var canonicalRequest = $"POST\n/\n\n{canonicalHeaders}\n{signedHeaders}\n{hashedRequestPayload}";

        var credentialScope = $"{date}/{Service}/tc3_request";
        var hashedCanonicalRequest = Sha256Hex(canonicalRequest);
        var stringToSign = $"{Algorithm}\n{timestamp}\n{credentialScope}\n{hashedCanonicalRequest}";

        var secretDate = HmacSha256(Encoding.UTF8.GetBytes($"TC3{_config.SecretKey}"), date);
        var secretService = HmacSha256(secretDate, Service);
        var secretSigning = HmacSha256(secretService, "tc3_request");
        var signature = ToHex(HmacSha256(secretSigning, stringToSign));

        return $"{Algorithm} Credential={_config.SecretId}/{credentialScope}, SignedHeaders={signedHeaders}, Signature={signature}";
    }

    private static TranslationResult ParseResponse(string responseBody)
    {
        using var document = JsonDocument.Parse(responseBody);
        var response = document.RootElement.GetProperty("Response");

        if (response.TryGetProperty("Error", out var error))
        {
            var message = error.TryGetProperty("Message", out var errorMessage)
                ? errorMessage.GetString()
                : "未知错误";
            return new TranslationResult($"腾讯云翻译失败：{message}");
        }

        if (response.TryGetProperty("TargetText", out var targetText))
        {
            return new TranslationResult(targetText.GetString() ?? "");
        }

        return new TranslationResult("腾讯云翻译返回格式异常。");
    }

    private static string NormalizeTencentLanguage(string language)
    {
        if (language.Equals("zh-CN", StringComparison.OrdinalIgnoreCase))
        {
            return "zh";
        }

        if (language.Equals("zh-TW", StringComparison.OrdinalIgnoreCase))
        {
            return "zh-TW";
        }

        return string.IsNullOrWhiteSpace(language) ? "auto" : language.Trim();
    }

    private static string Sha256Hex(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return ToHex(bytes);
    }

    private static byte[] HmacSha256(byte[] key, string value)
    {
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(value));
    }

    private static string ToHex(byte[] bytes)
    {
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
