using System.Text;

namespace OllamaClient;

internal static class OfflineDemo
{
    public static void Run(CliOptions options)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  ДЕМОНСТРАЦИОННЫЙ РЕЖИМ БЕЗ OLLAMA                               ║");
        Console.WriteLine("║  Показаны заранее подготовленные ответы для проверки логики.     ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("Чтобы получить настоящие ответы модели, запустите Ollama:");
        Console.WriteLine("  ollama serve");
        Console.WriteLine("  ollama pull codellama:7b");
        Console.WriteLine("  dotnet run --project Lab11/OllamaClient.csproj");
        Console.WriteLine();

        var runAll = options.Task == "all";

        if (runAll || options.Task == "a")
        {
            PrintHeader("ЗАДАНИЕ A", "Потоковая генерация кода с системным промптом");
            Console.WriteLine("Промпт: Напишите C# метод для поиска максимального элемента в массиве.");
            Console.WriteLine();
            Console.WriteLine("Ответ (демонстрационный):");
            Console.WriteLine();
            Console.WriteLine(
                """
                /// <summary>
                /// Возвращает максимальный элемент массива.
                /// </summary>
                public static T FindMax<T>(T[] items) where T : IComparable<T>
                {
                    if (items is null || items.Length == 0)
                        throw new ArgumentException("Массив не должен быть пустым.", nameof(items));

                    var max = items[0];
                    foreach (var item in items)
                    {
                        if (item.CompareTo(max) > 0)
                            max = item;
                    }

                    return max;
                }
                """);
            Console.WriteLine();
        }

        if (runAll || options.Task == "b")
        {
            PrintHeader("ЗАДАНИЕ B", "Интеллектуальный агент с управлением контекстом");
            Console.WriteLine("Пользователь: Создайте C# класс, реализующий потокобезопасный Singleton.");
            Console.WriteLine();
            Console.WriteLine("Ассистент (демонстрационный):");
            Console.WriteLine();
            Console.WriteLine(
                """
                public sealed class AppSettings
                {
                    private static readonly Lazy<AppSettings> LazyInstance =
                        new(() => new AppSettings(), LazyThreadSafetyMode.ExecutionAndPublication);

                    public static AppSettings Instance => LazyInstance.Value;

                    public string ApplicationName { get; set; } = "OllamaClient";

                    private AppSettings()
                    {
                    }
                }
                """);
            Console.WriteLine();
            Console.WriteLine("Пользователь: Добавьте в этот же класс XML-комментарии на русском языке.");
            Console.WriteLine();
            Console.WriteLine("Ассистент (учитывает предыдущий ответ, демонстрационный):");
            Console.WriteLine();
            Console.WriteLine(
                """
                /// <summary>
                /// Потокобезопасный класс настроек приложения (реализация Singleton).
                /// </summary>
                public sealed class AppSettings
                {
                    /// <summary>
                    /// Лениво создаёт единственный экземпляр класса.
                    /// </summary>
                    private static readonly Lazy<AppSettings> LazyInstance =
                        new(() => new AppSettings(), LazyThreadSafetyMode.ExecutionAndPublication);

                    /// <summary>
                    /// Единственный экземпляр настроек.
                    /// </summary>
                    public static AppSettings Instance => LazyInstance.Value;

                    /// <summary>
                    /// Имя приложения.
                    /// </summary>
                    public string ApplicationName { get; set; } = "OllamaClient";

                    /// <summary>
                    /// Закрытый конструктор запрещает создание экземпляров извне.
                    /// </summary>
                    private AppSettings()
                    {
                    }
                }
                """);
            Console.WriteLine();
            Console.WriteLine("Сообщений в контексте агента: 5 (system + два вопроса + два ответа).");
            Console.WriteLine();
        }

        if (runAll || options.Task == "c")
        {
            PrintHeader("ЗАДАНИЕ C", "Потоковое ревью кода с системным промптом");
            Console.WriteLine("Код для проверки:");
            Console.WriteLine(
                """
                public int CalculateAverage(int[] numbers) {
                    int sum = 0;
                    for (int i = 0; i <= numbers.Length; i++) {
                        sum += numbers[i];
                    }
                    return sum / numbers.Length;
                }
                """);
            Console.WriteLine();
            Console.WriteLine("Ревью (демонстрационное):");
            Console.WriteLine();
            Console.WriteLine(
                """
                1. Логические ошибки:
                   - Условие цикла i <= numbers.Length приводит к выходу за границы массива
                     на последней итерации (IndexOutOfRangeException). Нужно i < numbers.Length.
                   - Нет проверки numbers на null и на пустой массив — деление на 0
                     и NullReferenceException.

                2. Производительность:
                   - Целочисленное деление sum / numbers.Length теряет дробную часть.
                     Следует использовать (double)sum / numbers.Length.
                   - Для больших массивов возможен overflow типа int; лучше long или LINQ Average().

                3. Стиль:
                   - Отсутствуют XML-комментарии и проверка аргументов.
                   - Фигурные скобки оформлены в стиле K&R, что расходится с общепринятым
                     стилем C# (Allman).

                4. Безопасность:
                   - Отсутствует валидация входных данных на уровне публичного API.
                """);
            Console.WriteLine();
        }

        if (runAll || options.Task == "d")
        {
            PrintHeader("ЗАДАНИЕ D", "Конвейер из нескольких агентов");
            Console.WriteLine("Исходный запрос: Напишите C# метод для вычисления чисел Фибоначчи.");
            Console.WriteLine();
            Console.WriteLine("Агент 1/2 «Помощник по коду» обрабатывает запрос...");
            Console.WriteLine("Агент 1 завершён.");
            Console.WriteLine("Агент 2/2 «Ревьюер кода» обрабатывает запрос...");
            Console.WriteLine("Агент 2 завершён.");
            Console.WriteLine();
            Console.WriteLine("Финальный результат конвейера (ревью кода, демонстрационное):");
            Console.WriteLine();
            Console.WriteLine(
                """
                Сильные стороны:
                  - Используется итеративный подход O(n) вместо рекурсии.
                  - Есть проверка отрицательного аргумента.

                Замечания:
                  - Для n > 92 результат типа long переполняется; стоит использовать
                    BigInteger или сообщать об ограничении.
                  - Метод принимает int, но отрицательные значения обрабатываются
                    исключением — это нужно задокументировать в XML-комментарии.
                  - Рекомендуется добавить модульные тесты для n = 0, 1, 2 и граничных значений.

                Итоговая оценка: код корректен для типичных входных данных,
                после добавления проверки переполнения и тестов готов к использованию.
                """);
            Console.WriteLine();
        }

        Console.WriteLine("Демонстрация завершена (без обращения к Ollama).");
    }

    private static void PrintHeader(string task, string title)
    {
        Console.WriteLine();
        Console.WriteLine(new string('=', 70));
        Console.WriteLine($"{task}: {title}");
        Console.WriteLine(new string('=', 70));
        Console.WriteLine();
    }
}
