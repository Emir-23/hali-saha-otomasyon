using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using HaliSaha.Business.Interfaces;
using Microsoft.Extensions.Configuration;

namespace HaliSaha.Business.Services;

public class GeminiAiService : IGeminiAiService
{
    private readonly HttpClient _http;
    private readonly string? _apiKey;
    private readonly string _model;

    public GeminiAiService(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _apiKey = OkuApiKey(configuration);
        _model = configuration["Gemini:Model"] ?? "gemini-2.0-flash";
    }

    private static string? OkuApiKey(IConfiguration configuration)
    {
        try
        {
            var local = Path.Combine(AppContext.BaseDirectory, "gemini-key.local.txt");
            if (File.Exists(local))
            {
                var key = File.ReadAllText(local).Trim();
                if (!string.IsNullOrWhiteSpace(key) && !key.Contains("BURAYA", StringComparison.OrdinalIgnoreCase))
                    return key;
            }
        }
        catch { /* ignore */ }

        var cfg = configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(cfg) || cfg.Contains("BURAYA", StringComparison.OrdinalIgnoreCase))
            return null;
        return cfg;
    }

    public bool YapilandirilmisMi => !string.IsNullOrWhiteSpace(_apiKey) && _apiKey != "BURAYA_API_KEY";

    public async Task<string> AnalizUretAsync(string sistemBaglami, string kullaniciIcerigi)
    {
        if (!YapilandirilmisMi)
            throw new InvalidOperationException(
                "Gemini API anahtarı tanımlı değil. User Secrets veya appsettings.Development.json içine Gemini:ApiKey ekleyin.");

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

        var payload = new
        {
            system_instruction = new
            {
                parts = new[] { new { text = sistemBaglami } }
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = kullaniciIcerigi } }
                }
            },
            generationConfig = new
            {
                temperature = 0.4,
                maxOutputTokens = 2048
            }
        };

        using var response = await _http.PostAsJsonAsync(url, payload);
        var raw = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Gemini API hatası ({(int)response.StatusCode}): {raw}");

        using var doc = JsonDocument.Parse(raw);
        var sb = new StringBuilder();
        if (doc.RootElement.TryGetProperty("candidates", out var candidates))
        {
            foreach (var candidate in candidates.EnumerateArray())
            {
                if (!candidate.TryGetProperty("content", out var content)) continue;
                if (!content.TryGetProperty("parts", out var parts)) continue;
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var text))
                        sb.Append(text.GetString());
                }
            }
        }

        var sonuc = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(sonuc))
            throw new InvalidOperationException("Gemini boş yanıt döndürdü.");

        return sonuc;
    }
}
