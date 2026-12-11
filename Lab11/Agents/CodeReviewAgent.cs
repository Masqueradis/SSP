using System.Runtime.CompilerServices;
using OllamaClient.Services;

namespace OllamaClient.Agents;

public sealed class CodeReviewAgent : Agent
{
    public override string Name => "Ревьюер кода";

    public CodeReviewAgent(OllamaApiClient client, AgentConfig config) : base(client, config)
    {
    }

    public override Task<string> ProcessAsync(string input, CancellationToken cancellationToken = default)
    {
        return ChatAndRememberAsync(BuildReviewPrompt(input), cancellationToken);
    }

    public override IAsyncEnumerable<string> ProcessStreamAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        return StreamReviewAsync(input, cancellationToken);
    }

    private async IAsyncEnumerable<string> StreamReviewAsync(
        string input,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var chunk in ChatStreamAndRememberAsync(BuildReviewPrompt(input), cancellationToken))
        {
            yield return chunk;
        }
    }

    private static string BuildReviewPrompt(string code)
    {
        return $"""
                Проверьте следующий код на языке C# и дайте структурированный ответ:
                1. Оценка качества кода.
                2. Потенциальные ошибки и проблемы.
                3. Проблемы производительности.
                4. Проблемы безопасности.
                5. Рекомендации по лучшим практикам.

                Код:
                {code}
                """;
    }
}
