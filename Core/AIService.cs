using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.Core;

/// <summary>OpenAI Chat Completions-compatible provider with Server-Sent Events streaming.</summary>
public sealed class AIService(CredentialStore credentials)
{
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    public async Task StreamReplyAsync(AppSettings settings, IReadOnlyList<ChatMessage> history,
        Func<string, Task> onDelta, CancellationToken cancellationToken)
    {
        var apiKey = credentials.ReadApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("No API key is configured. Open Settings and add your provider API key.");
        if (!Uri.TryCreate(settings.ApiBaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp))
            throw new InvalidOperationException("API Base URL must be a valid HTTP or HTTPS URL.");
        if (string.IsNullOrWhiteSpace(settings.Model)) throw new InvalidOperationException("Model name cannot be empty.");

        var endpoint = new Uri(baseUri.ToString().TrimEnd('/') + "/chat/completions");
        var messages = new List<object> { new { role = "system", content = "You are a helpful desktop AI assistant. Be clear, accurate, and concise. Format answers with Markdown when useful." } };
        messages.AddRange(history.Select(m => (object)new { role = m.Role, content = m.Content }));
        var body = JsonSerializer.Serialize(new { model = settings.Model, stream = true, messages });
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (errorBody.Length > 2000) errorBody = errorBody[..2000];
            throw new HttpRequestException($"AI provider returned {(int)response.StatusCode} ({response.ReasonPhrase}). {errorBody}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        while (!reader.EndOfStream)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal)) continue;
            var data = line[5..].Trim();
            if (data == "[DONE]") break;
            using var document = JsonDocument.Parse(data);
            if (!document.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0) continue;
            var delta = choices[0].GetProperty("delta");
            if (!delta.TryGetProperty("content", out var content) || content.ValueKind == JsonValueKind.Null) continue;
            if (content.ValueKind == JsonValueKind.String)
            {
                string? part = content.GetString();
                if (!string.IsNullOrEmpty(part)) await onDelta(part);
            }
            else if (content.ValueKind == JsonValueKind.Array)
            {
                foreach (var segment in content.EnumerateArray())
                    if (segment.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                        await onDelta(text.GetString() ?? "");
            }
        }
    }
}
