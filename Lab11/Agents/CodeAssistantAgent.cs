using System.Runtime.CompilerServices;
using OllamaClient.Models;
using OllamaClient.Services;

namespace OllamaClient.Agents;

public sealed class CodeAssistantAgent : Agent
{
    public string Language { get; }

    public override string Name => "Помощник по коду";

    public CodeAssistantAgent(OllamaApiClient client, AgentConfig config, string language = "C#")
        : base(client, config)
    {
        Language = language;

        if (string.IsNullOrWhiteSpace(config.SystemPrompt))
        {
            Context.Messages.Add(new ChatMessage(
                "system",
                $"Вы — эксперт-разработчик на {language}. Отвечайте кратко, " +
                "давайте чистый и эффективный код с пояснениями."));
        }
    }

    public override Task<string> ProcessAsync(string input, CancellationToken cancellationToken = default)
    {
        return ChatAndRememberAsync(input, cancellationToken);
    }

    public override IAsyncEnumerable<string> ProcessStreamAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        return ChatStreamAndRememberAsync(input, cancellationToken);
    }
}
