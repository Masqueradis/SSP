using System.Runtime.CompilerServices;
using System.Text;
using OllamaClient.Models;
using OllamaClient.Services;

namespace OllamaClient.Agents;

public sealed class AgentConfig
{
    public string Model { get; set; } = "codellama:7b";

    public string SystemPrompt { get; set; } = string.Empty;

    public double Temperature { get; set; } = 0.7;

    public int MaxTokens { get; set; } = 512;

    public int NumCtx { get; set; } = 2048;
}

public sealed class AgentContext
{
    public List<ChatMessage> Messages { get; } = new();

    public Dictionary<string, object?> Variables { get; } = new();
}

public abstract class Agent
{
    protected OllamaApiClient Client { get; }

    protected AgentConfig Config { get; }

    protected AgentContext Context { get; } = new();

    protected Agent(OllamaApiClient client, AgentConfig config)
    {
        Client = client;
        Config = config;

        if (!string.IsNullOrWhiteSpace(config.SystemPrompt))
        {
            Context.Messages.Add(new ChatMessage("system", config.SystemPrompt));
        }
    }

    public abstract string Name { get; }

    public IReadOnlyList<ChatMessage> History => Context.Messages;

    public abstract Task<string> ProcessAsync(string input, CancellationToken cancellationToken = default);

    public virtual IAsyncEnumerable<string> ProcessStreamAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException($"Агент «{Name}» не поддерживает потоковый режим.");
    }

    protected async Task<string> ChatAndRememberAsync(string input, CancellationToken cancellationToken)
    {
        Context.Messages.Add(new ChatMessage("user", input));

        var response = await Client.ChatAsync(
            Config.Model,
            Context.Messages,
            Config.Temperature,
            Config.MaxTokens,
            Config.NumCtx,
            cancellationToken);

        var answer = response.Message?.Content ?? string.Empty;
        Context.Messages.Add(new ChatMessage("assistant", answer));
        return answer;
    }

    protected async IAsyncEnumerable<string> ChatStreamAndRememberAsync(
        string input,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Context.Messages.Add(new ChatMessage("user", input));
        var builder = new StringBuilder();

        await foreach (var chunk in Client.ChatStreamAsync(
                           Config.Model,
                           Context.Messages,
                           Config.Temperature,
                           Config.MaxTokens,
                           Config.NumCtx,
                           cancellationToken))
        {
            builder.Append(chunk);
            yield return chunk;
        }

        Context.Messages.Add(new ChatMessage("assistant", builder.ToString()));
    }
}
