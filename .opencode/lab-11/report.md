# Отчёт по лабораторной работе №11

**Тема:** Интеграция локальных LLM и интеллектуальных агентов (Ollama + C#)  
**Задания:** 1–6 (установка Ollama, REST-клиент, системные промпты, streaming, агент с контекстом, конвейер)  
**Среда:** Linux x86_64, .NET SDK 10.0.115, `net10.0`, Ollama 0.40.21, CPU-only (8 ядер, 7 ГБ RAM)  
**Модель:** `codellama:7b` (архитектура llama, 7B, квантование Q4_0, контекст 16 384 токена)  
**Проект:** `Lab11/`

## 1. Предметная область и цель исследования

Предметная область — интеграция локальных больших языковых моделей (LLM) в прикладные приложения. В отличие от облачных API, локальная модель работает на машине пользователя: данные не покидают компьютер, нет оплаты за токены и зависимости от внешнего сервиса. Платой за это становятся требования к памяти, скорости и качеству железа.

**Ollama** — фреймворк, который скачивает квантованные модели, запускает inference на CPU/GPU и предоставляет HTTP REST API на порту `11434`. Приложение на C# обращается к этому API так же, как к обычному веб-сервису.

Цель работы — разработать консольное приложение на C#, которое:

1. получает список локальных моделей и генерирует текст через REST API Ollama;
2. использует системные промпты для управления ролью и стилем модели;
3. поддерживает потоковый вывод (streaming);
4. реализует интеллектуальных агентов с историей сообщений и специализированными промптами;
5. строит конвейер из нескольких агентов;
6. корректно работает при недоступном сервере (offline-режим).

## 2. Архитектура решения и структура проекта

```text
Lab11/
├── OllamaClient.csproj          # net10.0, без внешних NuGet-пакетов
├── Program.cs                   # CLI, сценарии A–D, выбор модели
├── Models/
│   └── OllamaModels.cs          # DTO запросов/ответов REST API
├── Services/
│   └── OllamaApiClient.cs       # HTTP-клиент Ollama
├── Agents/
│   ├── Agent.cs                 # AgentConfig, AgentContext, базовый агент
│   ├── CodeAssistantAgent.cs    # агент-помощник по коду
│   ├── CodeReviewAgent.cs       # агент-ревьюер
│   ├── FactorialAgent.cs        # пример из методички
│   └── AgentPipeline.cs         # последовательный конвейер
└── Demo/
    └── OfflineDemo.cs           # демонстрация без Ollama
```

Поток данных:

```text
Program.cs
   │  выбирает модель, формирует запрос
   ▼
Agent / AgentPipeline ──► OllamaApiClient ──HTTP──► Ollama :11434
   ▲                          │                       │
   └──── история сообщений ◄──┘◄──── NDJSON-поток ◄────┘
```

| Компонент | Ответственность |
|---|---|
| `OllamaApiClient` | HTTP, JSON, таймауты, разбор streaming, ошибки |
| `Models` | Типизированные DTO (`GenerateRequest`, `ChatRequest`, `ChatResponse` и др.) |
| `Agent` | Системный промпт, история сообщений, общие методы чата |
| `CodeAssistantAgent` | Генерация кода с учётом контекста диалога |
| `CodeReviewAgent` | Структурированное ревью кода |
| `AgentPipeline` | Передача результата одного агента следующему |
| `Program` | Сценарии A–D, параметры CLI, offline-режим |

## 3. REST API Ollama и модели данных

Ollama предоставляет JSON API по адресу `http://localhost:11434`. Использованные эндпоинты:

| Эндпоинт | Метод | Назначение в работе |
|---|---|---|
| `/api/tags` | GET | Список установленных моделей, авто-выбор модели |
| `/api/generate` | POST | Генерация по промпту (задания A, C, факториал) |
| `/api/chat` | POST | Чат с историей сообщений (агенты, конвейер) |

Пример запроса к `/api/generate`:

```json
{
  "model": "codellama:7b",
  "prompt": "Напишите C# метод для поиска максимального элемента в массиве",
  "system": "Вы — эксперт-разработчик на C#",
  "stream": false,
  "options": {
    "temperature": 0.2,
    "num_predict": 128,
    "num_ctx": 2048
  }
}
```

При `"stream": false` сервер возвращает один JSON-объект с полем `response` и служебными полями (`eval_count`, `eval_duration`, `total_duration`). При `"stream": true` ответ приходит набором JSON-строк, разделённых переводом строки:

```json
{"response":"public ","done":false}
{"response":"static ","done":false}
{"response":"\n","done":true}
```

Клиент читает поток построчно и отдаёт фрагменты через `IAsyncEnumerable<string>`. Для этого используется `HttpClient.SendAsync` с `HttpCompletionOption.ResponseHeadersRead`, иначе `HttpClient` буферизовал бы весь ответ и streaming терял бы смысл.

Основные DTO (`Models/OllamaModels.cs`):

- `GenerateRequest` / `ChatRequest` — модель, промпт/сообщения, флаг `stream`, `OllamaOptions`;
- `OllamaOptions` — `temperature`, `num_predict`, `num_ctx`;
- `GenerateResponse` / `ChatResponse` — текст, `done`, длительности, счётчики токенов;
- `OllamaModelInfo` / `TagsResponse` — имя, размер, дата модификации модели.

Названия JSON-полей заданы через `[JsonPropertyName]`, поэтому C#-свойства остаются в привычном стиле (`MaxTokens`, `NumCtx`), а на провод уходят `num_predict`, `num_ctx`.

## 4. Описание кода

**`OllamaApiClient`.** Адрес берётся из аргумента, переменной `OLLAMA_HOST` или по умолчанию `http://localhost:11434`. Реализованы:

- `IsAvailableAsync` — быстрая проверка сервера с таймаутом 3 с;
- `ListModelsAsync` — `GET /api/tags`;
- `GenerateAsync` / `GenerateStreamAsync` — `/api/generate`;
- `ChatAsync` / `ChatStreamAsync` — `/api/chat`;
- собственное исключение `OllamaException` с HTTP-статусом и телом ответа.

Ключевой фрагмент потокового чтения:

```csharp
await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
using var reader = new StreamReader(stream);

while (true)
{
    var line = await reader.ReadLineAsync(cancellationToken);
    if (line is null) yield break;
    if (string.IsNullOrWhiteSpace(line)) continue;

    var chunk = ParseStreamLine(line, "response");
    if (!string.IsNullOrEmpty(chunk.Text))
        yield return chunk.Text;

    if (chunk.Done) yield break;
}
```

**Базовый агент.** `AgentConfig` хранит модель, системный промпт, температуру, лимит токенов и размер контекста. `AgentContext` — историю сообщений и словарь переменных. Базовый класс добавляет системное сообщение при создании и предлагает два метода:

```csharp
protected async Task<string> ChatAndRememberAsync(string input, CancellationToken ct)
{
    Context.Messages.Add(new ChatMessage("user", input));

    var response = await Client.ChatAsync(
        Config.Model, Context.Messages, Config.Temperature,
        Config.MaxTokens, Config.NumCtx, ct);

    var answer = response.Message?.Content ?? string.Empty;
    Context.Messages.Add(new ChatMessage("assistant", answer));
    return answer;
}
```

Именно накопление истории отличает агента от простого вызова API: второй вопрос видит первый ответ.

**`CodeAssistantAgent`** использует эти методы напрямую и поддерживает потоковый режим. **`CodeReviewAgent`** оборачивает входной код в структурированный промпт: качество, ошибки, производительность, безопасность, best practices. **`FactorialAgent`** демонстрирует `/api/generate` с системным промптом математического помощника.

**`AgentPipeline`** последовательно вызывает агентов, логируя номер шага, имя и время:

```csharp
var result = input;
for (var i = 0; i < _agents.Count; i++)
{
    log?.Invoke($"Агент {i + 1}/{_agents.Count} «{_agents[i].Name}» обрабатывает запрос...");
    result = await _agents[i].ProcessAsync(result, cancellationToken);
}
return result;
```

**`Program`** реализует сценарии A–D, авто-выбор модели (`codellama:7b` → другие известные → первая установленная) и параметры `--model`, `--task`, `--max-tokens`, `--url`, `--offline`, `--chat`, `--help`. Если сервер недоступен или моделей нет, запускается `OfflineDemo` с заранее подготовленными ответами — программа не падает и показывает логику работы.

## 5. Системные промпты и сценарии

| Сценарий | Промпт пользователя | Системный промпт (смысл) | Механизм |
|---|---|---|---|
| A | Написать метод поиска максимума в массиве | Эксперт C#, кратко, только код | `/api/generate` + streaming |
| B | Создать потокобезопасный Singleton; затем добавить XML-комментарии | Эксперт C#, отвечать по-русски | `/api/chat` + история (2 хода) |
| C | Проверить код `CalculateAverage` | Ревьюер: логика, производительность, стиль, безопасность | `/api/generate` + streaming |
| D | Написать метод Фибоначчи с обработкой ошибок | Генератор кода → затем ревьюер | Конвейер из двух агентов |

Системный промпт задаёт роль и ограничения до вопроса пользователя. В работе видно, что он влияет на структуру ответа: в задании C модель перечисляет категории проблем, а в задании D второй агент отвечает в формате ревью, а не генерации.

## 6. Процесс выполнения

### 6.1. Установка Ollama

Официальная ссылка на `.tgz` в версии 0.40.21 отдаёт 404: Linux-артефакт теперь называется `ollama-linux-amd64.tar.zst`. Установка выполнена без root в домашний каталог:

```bash
curl -L -o /tmp/opencode/ollama-linux-amd64.tar.zst \
  https://github.com/ollama/ollama/releases/download/v0.40.21/ollama-linux-amd64.tar.zst

tar --zstd -xf /tmp/opencode/ollama-linux-amd64.tar.zst -C ~/.local

OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama serve
```

Проверка: `curl http://127.0.0.1:11434/api/tags` → `{"models":[]}`.

### 6.2. Загрузка модели

```bash
OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama pull codellama:7b
OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama list
```

Результат: `codellama:7b`, 3.8 ГБ. Характеристики (`ollama show`): архитектура llama, 7B параметров, квантование Q4_0, контекст 16 384 токена.

### 6.3. Сборка и запуск

```bash
dotnet build Lab11/OllamaClient.csproj
dotnet run --project Lab11/OllamaClient.csproj -- --max-tokens 128
```

Сборка: `Build succeeded. 0 Warning(s), 0 Error(s)`.

## 7. Результаты

Полный прогон на реальной модели завершился успешно (код `0`), все задания A–D выполнены.

| Задание | Результат | Время / статистика |
|---|---|---|
| A. Генерация кода | Метод `FindMax` с комментарием, streaming | 353 символа за 32.7 с, первый фрагмент через 4.3 с |
| B. Агент с контекстом | Второй ответ дополнил тот же класс `Singleton` XML-комментариями | 5 сообщений в контексте (system + 2 вопроса + 2 ответа) |
| C. Ревью кода | Найдена ошибка `i <= numbers.Length` (выход за границы массива) | 519 символов за 73.8 с, первый фрагмент через 48.0 с |
| D. Конвейер | «Помощник по коду» → «Ревьюер кода», финальное ревью | 38.9 с + 33.8 с |

Пример ответа задания A:

```csharp
public static int FindMax(int[] arr)
{
    return arr.Max();
}
```

Пример начала ревью задания C:

```text
1. Logical errors:
* The loop condition `i <= numbers.Length` should be `i < numbers.Length`
  to avoid an out-of-bounds exception ...
```

Ответ задания C пришёл на английском: `codellama` лучше работает с английским, хотя системный промпт и интерфейс приложения русскоязычные. Кроме верной находки off-by-one, модель предложила сомнительную правку `sum += numbers[i] - numbers[i-1]`, то есть качество 7B-модели на CPU требует проверки человеком.

Проверка вспомогательных режимов:

| Проверка | Команда | Результат |
|---|---|---|
| Сборка | `dotnet build Lab11/OllamaClient.csproj` | 0 ошибок, 0 предупреждений |
| Offline-режим | `dotnet run ... -- --offline` | Код `0`, задания A–D с демонстрационными ответами |
| Некорректный параметр | `dotnet run ... -- --task z` | Код `1`, сообщение о допустимых значениях |
| Список моделей | `ollama list` | `codellama:7b`, 3.8 ГБ |

## 8. Оценка решения и ограничения

**Что работает корректно:**

- REST-клиент устойчиво обрабатывает JSON, HTTP-ошибки, таймауты и отмену;
- streaming действительно потоковый: первые фрагменты приходят до завершения ответа (4.3 с в тёплом запуске);
- агент учитывает историю: второй вопрос продолжает первый, число сообщений в контексте — 5;
- конвейер передаёт сгенерированный код следующему агенту и логирует шаги;
- при отсутствии Ollama приложение не падает, а показывает offline-демонстрацию.

**Ограничения среды и модели:**

- нет GPU, 7 ГБ RAM, модель 7B занимает ~4 ГБ и частично уходит в swap; скорость — 7–11 символов/с, загрузка модели ~30 с;
- из-за лимита `num_predict=128` ответы обрезаются на полуслове — это ожидаемое поведение параметра, а не ошибка;
- `codellama:7b` отвечает на английском и иногда даёт неверные рекомендации; для русского языка и качества кода лучше подходят более крупные или специализированные модели;
- для реальной работы с длинными диалогами нужен контроль размера контекста (`num_ctx`) и обрезка истории.

**Безопасность:** приложение обращается только к `localhost`, не передаёт данные во внешние сервисы; системные промпты не являются защитой от prompt injection, поэтому вывод модели нельзя исполнять автоматически.

## 9. Выводы и возможные улучшения

- Изучена архитектура «локальная LLM как HTTP-сервис»: Ollama + REST API + клиент на C#.
- Реализованы все ключевые механизмы методички: `/api/tags`, `/api/generate`, `/api/chat`, системные промпты, streaming, агент с контекстом и конвейер.
- Показано, что интеллектуальный агент отличается от простого вызова API наличием роли, истории и специализированных промптов, а конвейер позволяет разделить генерацию и проверку кода.
- Локальный запуск на CPU без GPU возможен, но медленный; для комфортной работы нужна GPU или модель меньшего размера (`llama3.2:1b`).

Возможные улучшения:

1. Добавить RAG: индексировать документацию проекта и подмешивать релевантные фрагменты в промпт.
2. Реализовать tool calling / function calling (например, запуск компилятора и тестов для проверки сгенерированного кода).
3. Добавить повторные попытки с экспоненциальной задержкой и ограничение скорости запросов.
4. Сделать выбор модели на уровне сценария (код — `codellama`, ревью — `deepseek-coder`, диалог — `llama3.2`).
5. Добавить юнит-тесты клиента на подменённом `HttpMessageHandler` и интеграционные тесты с тестовым сервером.
6. Сделать GUI (Avalonia) или веб-интерфейс (ASP.NET Core + SignalR) с потоковым выводом.
7. Хранить историю диалога в файле/БД и поддерживать несколько независимых сессий агентов.
8. Настроить шаблоны промптов и версионирование, чтобы сравнивать качество ответов.

## 10. Команды запуска

```bash
# 1. Сервер Ollama (если ещё не запущен)
OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama serve

# 2. Модель
ollama pull codellama:7b

# 3. Сборка и полная демонстрация
dotnet build Lab11/OllamaClient.csproj
dotnet run --project Lab11/OllamaClient.csproj

# 4. Отдельные сценарии и режимы
dotnet run --project Lab11/OllamaClient.csproj -- --task a --max-tokens 128
dotnet run --project Lab11/OllamaClient.csproj -- --task d
dotnet run --project Lab11/OllamaClient.csproj -- --offline
dotnet run --project Lab11/OllamaClient.csproj -- --chat
```

Ответы на контрольные вопросы находятся в `.opencode/lab-11/answers.md`, пошаговая инструкция проверки — в `.opencode/lab-11/testing-guide.md`.
