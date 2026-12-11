using System.Diagnostics;

namespace OllamaClient.Agents;

public sealed class AgentPipeline
{
    private readonly List<Agent> _agents = new();

    public IReadOnlyList<Agent> Agents => _agents;

    public void AddAgent(Agent agent)
    {
        _agents.Add(agent);
    }

    public async Task<string> ProcessAsync(
        string input,
        Action<string>? log = null,
        CancellationToken cancellationToken = default)
    {
        if (_agents.Count == 0)
        {
            throw new InvalidOperationException("В конвейере нет ни одного агента.");
        }

        var result = input;

        for (var i = 0; i < _agents.Count; i++)
        {
            log?.Invoke($"Агент {i + 1}/{_agents.Count} «{_agents[i].Name}» обрабатывает запрос...");
            var stopwatch = Stopwatch.StartNew();
            result = await _agents[i].ProcessAsync(result, cancellationToken);
            stopwatch.Stop();
            log?.Invoke($"Агент {i + 1} завершён за {stopwatch.Elapsed.TotalSeconds:F1} с.");
        }

        return result;
    }
}
