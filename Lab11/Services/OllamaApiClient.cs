using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using OllamaClient.Models;

namespace OllamaClient.Services;

public sealed class OllamaException : Exception
{
    public HttpStatusCode? StatusCode { get; }

    public OllamaException(string message, HttpStatusCode? statusCode = null) : base(message)
    {
        StatusCode = statusCode;
    }
}

public sealed class OllamaApiClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly HttpClient _httpClient;
    private readonly bool _disposeHttpClient;

    public string BaseUrl { get; }

    public OllamaApiClient(string? baseUrl = null)
    {
        BaseUrl = ResolveBaseUrl(baseUrl);
        _httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _disposeHttpClient = true;
    }

    public OllamaApiClient(HttpClient httpClient, string? baseUrl = null)
    {
        _httpClient = httpClient;
        BaseUrl = ResolveBaseUrl(baseUrl);
        _disposeHttpClient = false;
    }

    private static string ResolveBaseUrl(string? baseUrl)
    {
        var value = string.IsNullOrWhiteSpace(baseUrl)
            ? Environment.GetEnvironmentVariable("OLLAMA_HOST")
            : baseUrl;

        if (string.IsNullOrWhiteSpace(value))
        {
            value = "http://localhost:11434";
        }

        value = value.Trim().TrimEnd('/');

        if (!value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            value = "http://" + value;
        }

        return value;
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            await ListModelsAsync(cts.Token);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<List<OllamaModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync($"{BaseUrl}/api/tags", cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body);

        var tags = JsonSerializer.Deserialize<TagsResponse>(body, JsonOptions) ?? new TagsResponse();
        return tags.Models;
    }

    public async Task<GenerateResponse> GenerateAsync(
        string model,
        string prompt,
        string? systemPrompt = null,
        double temperature = 0.7,
        int? maxTokens = null,
        CancellationToken cancellationToken = default)
    {
        var request = new GenerateRequest
        {
            Model = model,
            Prompt = prompt,
            System = systemPrompt,
            Stream = false,
            Options = new OllamaOptions
            {
                Temperature = temperature,
                NumPredict = maxTokens
            }
        };

        using var content = CreateJsonContent(request);
        using var response = await _httpClient.PostAsync($"{BaseUrl}/api/generate", content, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body);

        return JsonSerializer.Deserialize<GenerateResponse>(body, JsonOptions)
               ?? throw new OllamaException("Ollama вернула пустой ответ на /api/generate.");
    }

    public async IAsyncEnumerable<string> GenerateStreamAsync(
        string model,
        string prompt,
        string? systemPrompt = null,
        double temperature = 0.7,
        int? maxTokens = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new GenerateRequest
        {
            Model = model,
            Prompt = prompt,
            System = systemPrompt,
            Stream = true,
            Options = new OllamaOptions
            {
                Temperature = temperature,
                NumPredict = maxTokens
            }
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/generate")
        {
            Content = CreateJsonContent(request)
        };

        using var response = await _httpClient.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            EnsureSuccess(response, errorBody);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                yield break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var chunk = ParseStreamLine(line, "response");
            if (!string.IsNullOrEmpty(chunk.Text))
            {
                yield return chunk.Text;
            }

            if (chunk.Done)
            {
                yield break;
            }
        }
    }

    public async Task<ChatResponse> ChatAsync(
        string model,
        IEnumerable<ChatMessage> messages,
        double temperature = 0.7,
        int? maxTokens = null,
        int? contextSize = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ChatRequest
        {
            Model = model,
            Messages = messages.ToList(),
            Stream = false,
            Options = new OllamaOptions
            {
                Temperature = temperature,
                NumPredict = maxTokens,
                NumCtx = contextSize
            }
        };

        using var content = CreateJsonContent(request);
        using var response = await _httpClient.PostAsync($"{BaseUrl}/api/chat", content, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body);

        return JsonSerializer.Deserialize<ChatResponse>(body, JsonOptions)
               ?? throw new OllamaException("Ollama вернула пустой ответ на /api/chat.");
    }

    public async IAsyncEnumerable<string> ChatStreamAsync(
        string model,
        IEnumerable<ChatMessage> messages,
        double temperature = 0.7,
        int? maxTokens = null,
        int? contextSize = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new ChatRequest
        {
            Model = model,
            Messages = messages.ToList(),
            Stream = true,
            Options = new OllamaOptions
            {
                Temperature = temperature,
                NumPredict = maxTokens,
                NumCtx = contextSize
            }
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/chat")
        {
            Content = CreateJsonContent(request)
        };

        using var response = await _httpClient.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            EnsureSuccess(response, errorBody);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                yield break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var chunk = ParseChatStreamLine(line);
            if (!string.IsNullOrEmpty(chunk.Text))
            {
                yield return chunk.Text;
            }

            if (chunk.Done)
            {
                yield break;
            }
        }
    }

    private static (string? Text, bool Done) ParseStreamLine(string line, string propertyName)
    {
        using var document = JsonDocument.Parse(line);
        var root = document.RootElement;

        if (root.TryGetProperty("error", out var error))
        {
            throw new OllamaException(error.GetString() ?? "Неизвестная ошибка Ollama.");
        }

        string? text = null;
        if (root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
        {
            text = value.GetString();
        }

        var done = root.TryGetProperty("done", out var doneElement) &&
                   doneElement.ValueKind == JsonValueKind.True;

        return (text, done);
    }

    private static (string? Text, bool Done) ParseChatStreamLine(string line)
    {
        using var document = JsonDocument.Parse(line);
        var root = document.RootElement;

        if (root.TryGetProperty("error", out var error))
        {
            throw new OllamaException(error.GetString() ?? "Неизвестная ошибка Ollama.");
        }

        string? text = null;
        if (root.TryGetProperty("message", out var message) &&
            message.TryGetProperty("content", out var contentElement) &&
            contentElement.ValueKind == JsonValueKind.String)
        {
            text = contentElement.GetString();
        }

        var done = root.TryGetProperty("done", out var doneElement) &&
                   doneElement.ValueKind == JsonValueKind.True;

        return (text, done);
    }

    private static StringContent CreateJsonContent<T>(T value)
    {
        return new StringContent(
            JsonSerializer.Serialize(value, JsonOptions),
            Encoding.UTF8,
            "application/json");
    }

    private static void EnsureSuccess(HttpResponseMessage response, string body)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw new OllamaException(
            $"Ollama вернула {(int)response.StatusCode} {response.ReasonPhrase}. Ответ сервера: {body}",
            response.StatusCode);
    }

    public void Dispose()
    {
        if (_disposeHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
