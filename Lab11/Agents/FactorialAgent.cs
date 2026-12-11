using System.Runtime.CompilerServices;
using OllamaClient.Services;

namespace OllamaClient.Agents;

public sealed class FactorialAgent : Agent
{
    public override string Name => "Калькулятор факториала";

    public FactorialAgent(OllamaApiClient client, AgentConfig config) : base(client, config)
    {
    }

    public override async Task<string> ProcessAsync(string input, CancellationToken cancellationToken = default)
    {
        var response = await Client.GenerateAsync(
            Config.Model,
            BuildPrompt(input),
            Config.SystemPrompt,
            Config.Temperature,
            Config.MaxTokens,
            cancellationToken);

        return response.Response;
    }

    public override async IAsyncEnumerable<string> ProcessStreamAsync(
        string input,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var chunk in Client.GenerateStreamAsync(
                           Config.Model,
                           BuildPrompt(input),
                           Config.SystemPrompt,
                           Config.Temperature,
                           Config.MaxTokens,
                           cancellationToken))
        {
            yield return chunk;
        }
    }

    private static string BuildPrompt(string input)
    {
        return $"""
                Вычисли факториал числа {input}.
                Покажи пошаговое вычисление и итоговый результат.
                Если число большое, запиши результат в научной нотации.
                """;
    }
}
