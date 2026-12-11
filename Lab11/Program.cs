using System.Diagnostics;
using System.Text;
using OllamaClient.Agents;
using OllamaClient.Models;
using OllamaClient.Services;

namespace OllamaClient;

internal static class Program
{
    private const string DefaultSystemPrompt =
        "Вы — эксперт-разработчик на C#. Отвечайте на русском языке, кратко и по делу. " +
        "Приводите чистый, эффективный код с пояснениями.";

    private static readonly string[] PreferredModels =
    {
        "codellama:7b",
        "codellama",
        "deepseek-coder:6.7b",
        "qwen2.5-coder:1.5b",
        "llama3.2:1b"
    };

    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        CliOptions options;
        try
        {
            options = CliOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine(ex.Message);
            PrintHelp();
            return 1;
        }

        if (options.ShowHelp)
        {
            PrintHelp();
            return 0;
        }

        PrintHeader();

        using var client = new OllamaApiClient(options.BaseUrl);
        Console.WriteLine($"Адрес Ollama: {client.BaseUrl}");
        Console.Write("Проверка сервера... ");

        var available = !options.Offline && await client.IsAvailableAsync();
        if (!available)
        {
            Console.WriteLine(options.Offline ? "пропущена (режим --offline)" : "сервер недоступен");
            Console.WriteLine();
            OfflineDemo.Run(options);
            return 0;
        }

        Console.WriteLine("OK");

        var models = await client.ListModelsAsync();
        PrintModels(models);

        if (options.Interactive)
        {
            await RunInteractiveChatAsync(client, models, options);
            return 0;
        }

        var model = SelectModel(models, options.Model);
        if (model is null)
        {
            Console.WriteLine("Не найдено ни одной модели. Загрузите модель командой:");
            Console.WriteLine("  ollama pull codellama:7b");
            Console.WriteLine();
            OfflineDemo.Run(options);
            return 0;
        }

        Console.WriteLine();
        Console.WriteLine($"Используемая модель: {model}");
        Console.WriteLine("Режим: реальная генерация через Ollama");
        Console.WriteLine();

        var cancellationToken = CancellationToken.None;
        var runAll = options.Task == "all";

        try
        {
            if (runAll || options.Task == "a")
            {
                await RunTaskAAsync(client, model, options, cancellationToken);
            }

            if (runAll || options.Task == "b")
            {
                await RunTaskBAsync(client, model, options, cancellationToken);
            }

            if (runAll || options.Task == "c")
            {
                await RunTaskCAsync(client, model, options, cancellationToken);
            }

            if (runAll || options.Task == "d")
            {
                await RunTaskDAsync(client, model, options, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is OllamaException or HttpRequestException or TaskCanceledException)
        {
            Console.WriteLine();
            Console.WriteLine($"Ошибка при обращении к Ollama: {ex.Message}");
            Console.WriteLine("Убедитесь, что сервер запущен командой: ollama serve");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine("Демонстрация завершена.");
        return 0;
    }

    private static async Task RunTaskAAsync(
        OllamaApiClient client,
        string model,
        CliOptions options,
        CancellationToken cancellationToken)
    {
        PrintTaskHeader("ЗАДАНИЕ A", "Потоковая генерация кода с системным промптом");

        const string prompt =
            "Напишите C# метод для поиска максимального элемента в массиве. " +
            "Верните только код метода с кратким комментарием.";

        Console.WriteLine($"Промпт: {prompt}");
        Console.WriteLine();
        Console.WriteLine("Ответ (потоковый вывод):");
        Console.WriteLine();

        var stopwatch = Stopwatch.StartNew();
        var chars = 0;
        TimeSpan? firstChunkAt = null;

        await foreach (var chunk in client.GenerateStreamAsync(
                           model,
                           prompt,
                           DefaultSystemPrompt,
                           temperature: 0.2,
                           maxTokens: options.MaxTokens,
                           cancellationToken: cancellationToken))
        {
            firstChunkAt ??= stopwatch.Elapsed;
            chars += chunk.Length;
            Console.Write(chunk);
        }

        stopwatch.Stop();
        Console.WriteLine();
        PrintStats(stopwatch.Elapsed, firstChunkAt, chars);
    }

    private static async Task RunTaskBAsync(
        OllamaApiClient client,
        string model,
        CliOptions options,
        CancellationToken cancellationToken)
    {
        PrintTaskHeader("ЗАДАНИЕ B", "Интеллектуальный агент с управлением контекстом");

        var config = new AgentConfig
        {
            Model = model,
            SystemPrompt = DefaultSystemPrompt,
            Temperature = 0.2,
            MaxTokens = options.MaxTokens,
            NumCtx = 2048
        };

        var assistant = new CodeAssistantAgent(client, config);

        const string firstQuestion =
            "Создайте C# класс, реализующий потокобезопасный паттерн Singleton. Приведите только код.";

        Console.WriteLine($"Пользователь: {firstQuestion}");
        Console.WriteLine();

        var firstAnswer = await assistant.ProcessAsync(firstQuestion, cancellationToken);

        Console.WriteLine("Ассистент:");
        Console.WriteLine(firstAnswer);
        Console.WriteLine();

        const string secondQuestion =
            "Добавьте в этот же класс XML-комментарии на русском языке. Верните полный код класса.";

        Console.WriteLine($"Пользователь: {secondQuestion}");
        Console.WriteLine();

        var secondAnswer = await assistant.ProcessAsync(secondQuestion, cancellationToken);

        Console.WriteLine("Ассистент (учитывает предыдущий ответ):");
        Console.WriteLine(secondAnswer);
        Console.WriteLine();
        Console.WriteLine($"Сообщений в контексте агента: {assistant.History.Count} " +
                          "(system + два вопроса + два ответа).");
    }

    private static async Task RunTaskCAsync(
        OllamaApiClient client,
        string model,
        CliOptions options,
        CancellationToken cancellationToken)
    {
        PrintTaskHeader("ЗАДАНИЕ C", "Потоковое ревью кода с системным промптом");

        const string systemPrompt =
            "Вы — полезный ревьювер кода. Анализируйте код на: " +
            "1) логические ошибки; 2) проблемы производительности; " +
            "3) нарушения стиля; 4) уязвимости безопасности. " +
            "Отвечайте на русском языке, структурированно и конструктивно.";

        const string codeToReview =
            """
            public int CalculateAverage(int[] numbers) {
                int sum = 0;
                for (int i = 0; i <= numbers.Length; i++) {
                    sum += numbers[i];
                }
                return sum / numbers.Length;
            }
            """;

        Console.WriteLine("Код для проверки:");
        Console.WriteLine(codeToReview);
        Console.WriteLine();
        Console.WriteLine("Ревью (потоковый вывод):");
        Console.WriteLine();

        var stopwatch = Stopwatch.StartNew();
        var chars = 0;
        TimeSpan? firstChunkAt = null;

        await foreach (var chunk in client.GenerateStreamAsync(
                           model,
                           codeToReview,
                           systemPrompt,
                           temperature: 0.2,
                           maxTokens: options.MaxTokens,
                           cancellationToken: cancellationToken))
        {
            firstChunkAt ??= stopwatch.Elapsed;
            chars += chunk.Length;
            Console.Write(chunk);
        }

        stopwatch.Stop();
        Console.WriteLine();
        PrintStats(stopwatch.Elapsed, firstChunkAt, chars);
    }

    private static async Task RunTaskDAsync(
        OllamaApiClient client,
        string model,
        CliOptions options,
        CancellationToken cancellationToken)
    {
        PrintTaskHeader("ЗАДАНИЕ D", "Конвейер из нескольких агентов");

        var generatorConfig = new AgentConfig
        {
            Model = model,
            SystemPrompt = "Вы — эксперт по генерации кода на C#. Пишите компактный код " +
                           "с обработкой ошибок и документацией.",
            Temperature = 0.2,
            MaxTokens = options.MaxTokens,
            NumCtx = 2048
        };

        var reviewerConfig = new AgentConfig
        {
            Model = model,
            SystemPrompt = "Вы — эксперт по ревью кода на C#. Отвечайте структурированно, " +
                           "кратко и только по существу.",
            Temperature = 0.2,
            MaxTokens = options.MaxTokens,
            NumCtx = 2048
        };

        var pipeline = new AgentPipeline();
        pipeline.AddAgent(new CodeAssistantAgent(client, generatorConfig));
        pipeline.AddAgent(new CodeReviewAgent(client, reviewerConfig));

        const string prompt =
            "Напишите C# метод для вычисления последовательности Фибоначчи " +
            "с обработкой ошибок и документацией.";

        Console.WriteLine($"Исходный запрос: {prompt}");
        Console.WriteLine();

        var result = await pipeline.ProcessAsync(prompt, Console.WriteLine, cancellationToken);

        Console.WriteLine();
        Console.WriteLine("Финальный результат конвейера (ревью кода):");
        Console.WriteLine(result);
    }

    private static async Task RunInteractiveChatAsync(
        OllamaApiClient client,
        List<OllamaModelInfo> models,
        CliOptions options)
    {
        var model = SelectModel(models, options.Model);
        if (model is null)
        {
            Console.WriteLine("Не найдено ни одной модели. Загрузите модель: ollama pull codellama:7b");
            return;
        }

        var config = new AgentConfig
        {
            Model = model,
            SystemPrompt = DefaultSystemPrompt,
            Temperature = 0.7,
            MaxTokens = options.MaxTokens,
            NumCtx = 2048
        };

        var assistant = new CodeAssistantAgent(client, config);

        Console.WriteLine();
        Console.WriteLine($"Интерактивный чат с моделью {model}.");
        Console.WriteLine("Введите 'exit' для выхода.");
        Console.WriteLine();

        while (true)
        {
            Console.Write("Вы: ");
            var input = Console.ReadLine();

            if (input is null ||
                input.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase) ||
                input.Trim().Equals("выход", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Завершение работы.");
                break;
            }

            if (string.IsNullOrWhiteSpace(input))
            {
                continue;
            }

            Console.Write("Ассистент: ");

            await foreach (var chunk in assistant.ProcessStreamAsync(input))
            {
                Console.Write(chunk);
            }

            Console.WriteLine();
            Console.WriteLine();
        }
    }

    private static string? SelectModel(List<OllamaModelInfo> models, string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested))
        {
            var exact = models.FirstOrDefault(m =>
                m.Name.Equals(requested, StringComparison.OrdinalIgnoreCase));

            if (exact is not null)
            {
                return exact.Name;
            }

            Console.WriteLine($"Модель «{requested}» не найдена, выбираю автоматически.");
        }

        foreach (var preferred in PreferredModels)
        {
            var family = preferred.Split(':')[0];

            var match = models.FirstOrDefault(m =>
                            m.Name.Equals(preferred, StringComparison.OrdinalIgnoreCase))
                        ?? models.FirstOrDefault(m =>
                            m.Name.StartsWith(family + ":", StringComparison.OrdinalIgnoreCase))
                        ?? models.FirstOrDefault(m =>
                            m.Name.Equals(family, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                return match.Name;
            }
        }

        return models.FirstOrDefault()?.Name;
    }

    private static void PrintModels(List<OllamaModelInfo> models)
    {
        if (models.Count == 0)
        {
            Console.WriteLine("Установленных моделей нет.");
            return;
        }

        Console.WriteLine($"Установленные модели ({models.Count}):");
        foreach (var model in models)
        {
            Console.WriteLine($"  - {model.Name} ({model.SizeInGigabytes:F1} ГБ)");
        }
    }

    private static void PrintStats(TimeSpan elapsed, TimeSpan? firstChunkAt, int chars)
    {
        var seconds = Math.Max(elapsed.TotalSeconds, 0.001);
        var firstChunk = firstChunkAt is null
            ? string.Empty
            : $", первый фрагмент через {firstChunkAt.Value.TotalSeconds:F1} с";

        Console.WriteLine();
        Console.WriteLine($"Статистика: {chars} символов за {seconds:F1} с " +
                          $"({chars / seconds:F0} симв./с{firstChunk}).");
    }

    private static void PrintTaskHeader(string task, string title)
    {
        Console.WriteLine();
        Console.WriteLine(new string('=', 70));
        Console.WriteLine($"{task}: {title}");
        Console.WriteLine(new string('=', 70));
        Console.WriteLine();
    }

    private static void PrintHeader()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║   Лабораторная работа №11. Интеграция локальных LLM и агентов    ║");
        Console.WriteLine("║   Клиент REST API Ollama на C# / .NET                           ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
    }

    private static void PrintHelp()
    {
        Console.WriteLine("Использование: dotnet run --project Lab11/OllamaClient.csproj [параметры]");
        Console.WriteLine();
        Console.WriteLine("Параметры:");
        Console.WriteLine("  --model <имя>       Модель Ollama (по умолчанию выбирается автоматически).");
        Console.WriteLine("  --task <a|b|c|d|all> Выполнить только одно задание (по умолчанию all).");
        Console.WriteLine("  --max-tokens <N>    Ограничение длины ответа (num_predict), по умолчанию 256.");
        Console.WriteLine("  --url <адрес>       Адрес Ollama (по умолчанию http://localhost:11434).");
        Console.WriteLine("  --offline           Демонстрационный режим без Ollama.");
        Console.WriteLine("  --chat              Интерактивный чат с моделью.");
        Console.WriteLine("  --help              Показать эту справку.");
        Console.WriteLine();
        Console.WriteLine("Примеры:");
        Console.WriteLine("  dotnet run --project Lab11/OllamaClient.csproj");
        Console.WriteLine("  dotnet run --project Lab11/OllamaClient.csproj -- --task a");
        Console.WriteLine("  dotnet run --project Lab11/OllamaClient.csproj -- --offline");
        Console.WriteLine("  dotnet run --project Lab11/OllamaClient.csproj -- --chat");
    }
}

internal sealed class CliOptions
{
    public bool Offline { get; private set; }

    public bool ShowHelp { get; private set; }

    public bool Interactive { get; private set; }

    public string? Model { get; private set; }

    public string? BaseUrl { get; private set; }

    public string Task { get; private set; } = "all";

    public int MaxTokens { get; private set; } = 256;

    public static CliOptions Parse(string[] args)
    {
        var result = new CliOptions();

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--offline":
                    result.Offline = true;
                    break;
                case "--chat":
                    result.Interactive = true;
                    break;
                case "--help" or "-h":
                    result.ShowHelp = true;
                    break;
                case "--model":
                    result.Model = NextValue(args, ref i, "--model");
                    break;
                case "--url":
                    result.BaseUrl = NextValue(args, ref i, "--url");
                    break;
                case "--task":
                    result.Task = NextValue(args, ref i, "--task").ToLowerInvariant();
                    break;
                case "--max-tokens":
                    var value = NextValue(args, ref i, "--max-tokens");
                    if (!int.TryParse(value, out var maxTokens) || maxTokens <= 0)
                    {
                        throw new ArgumentException(
                            $"Некорректное значение для --max-tokens: «{value}». Ожидается положительное целое число.");
                    }

                    result.MaxTokens = maxTokens;
                    break;
                default:
                    throw new ArgumentException($"Неизвестный параметр: {args[i]}");
            }
        }

        if (result.Task is not ("all" or "a" or "b" or "c" or "d"))
        {
            throw new ArgumentException(
                $"Некорректное значение для --task: «{result.Task}». Допустимо: a, b, c, d, all.");
        }

        return result;
    }

    private static string NextValue(string[] args, ref int index, string name)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Параметр {name} требует значения.");
        }

        index++;
        return args[index];
    }
}
