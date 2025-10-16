using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

public sealed class OpenAIDescriber
{
    private readonly HttpClient _http;
    private readonly string _model;
    private readonly bool _isAzure;

    public OpenAIDescriber(string apiKey, string? baseUrl = null, string? model = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("Missing OpenAI API key.", nameof(apiKey));

        // Public OpenAI base URL must include /v1 for convenience
        var finalBase = string.IsNullOrWhiteSpace(baseUrl)
            ? "https://api.openai.com/v1/"
            : baseUrl.TrimEnd('/') + "/";

        _isAzure = finalBase.Contains(".azure.com/", StringComparison.OrdinalIgnoreCase);

        _http = new HttpClient { BaseAddress = new Uri(finalBase) };
        if (_isAzure)
        {
            // Azure header key is "api-key"
            _http.DefaultRequestHeaders.Add("api-key", apiKey);
        }
        else
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        _model = string.IsNullOrWhiteSpace(model) ? "gpt-4o-mini" : model;
    }

    public async Task<string> DescribeImageAsync(byte[] imageBytes, string? name, string? hint)
    {
        var b64 = Convert.ToBase64String(imageBytes);
        // Use a proper data URL. If you know the real MIME, replace image/png accordingly.
        var imageDataUri = $"data:image/png;base64,{b64}";

        var system = "You generate concise, accurate alt text for accessibility (PDF/UA). Avoid 'Image of'.";
        var userText = BuildImagePrompt(name, hint);

        var payload = new
        {
            model = _model,
            messages = new object[]
            {
                new { role = "system", content = system },
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new { type = "text", text = userText },
                        new { type = "image_url", image_url = new { url = imageDataUri } }
                    }
                }
            }
        };

        return await PostForTextAsync(GetChatPath(), payload);
    }

    public async Task<string> DescribeFieldAsync(string composite)
    {
        var payload = new
        {
            model = _model,
            temperature = 0,
            response_format = new { type = "text" }, // ask for raw text
            messages = new[]
        {
            new { role = "system", content =
                "Write a short, plain-text label/tooltip. " +
                "Do NOT use Markdown, asterisks, quotes, code blocks, or emojis." },
            new { role = "user", content =
                $"Generate a descriptive text for this:\n{composite}\n" +
                "Keep it under 10 words. Plain text only." }
        }
        };

        return await PostForTextAsync(GetChatPath(), payload);
    }

    public async Task<string> DescribeHtmlTableAsync(string html)
    {
        var payload = new
        {
            model = _model,
            messages = new[]
            {
                new { role = "system", content = "Summarize an HTML data table in one short sentence." },
                new { role = "user",   content = "Describe what this table represents:\n\n" + html }
            }
        };
        return await PostForTextAsync(GetChatPath(), payload);
    }

    private string GetChatPath()
    {
        // Public: /v1/chat/completions
        // Azure:  /openai/deployments/{deployment}/chat/completions?api-version=YYYY-MM-DD
        // If you're on Azure, pass a baseUrl already pointing to the deployment path incl. api-version
        return _isAzure ? "chat/completions" : "chat/completions";
    }

    private static string BuildImagePrompt(string? name, string? hint)
    {
        var sb = new StringBuilder("Provide concise alt text.");
        if (!string.IsNullOrWhiteSpace(name)) sb.Append($" Name: '{name}'.");
        if (!string.IsNullOrWhiteSpace(hint)) sb.Append(' ').Append(hint);
        return sb.ToString();
    }

    private async Task<string> PostForTextAsync(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var resp = await _http.PostAsync(path, content);
        var body = await resp.Content.ReadAsStringAsync();

        if (!resp.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"OpenAI error {(int)resp.StatusCode} {resp.ReasonPhrase}: {body}");
        }

        using var doc = JsonDocument.Parse(body);
        var choices = doc.RootElement.GetProperty("choices");
        if (choices.GetArrayLength() == 0) return string.Empty;
        var msg = choices[0].GetProperty("message");
        return msg.GetProperty("content").GetString() ?? string.Empty;
    }
}
