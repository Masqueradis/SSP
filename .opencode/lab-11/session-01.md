# Сессия 01 — Лабораторная работа №11

**Дата:** 2026-12-11  
**Среда:** Linux (x86_64), .NET SDK 10.0.115, Ollama 0.40.21, CPU-only (8 ядер, 7 ГБ RAM, GPU нет)  
**Тема:** Интеграция локальных LLM и интеллектуальных агентов (Ollama + C#)  
**Методичка:** `.opencode/lab-11/Лабраб_OLLAMABigLanguage31Jul.docx`

## Постановка задачи

1. Изучить методичку: установка Ollama, загрузка локальных моделей, REST API, системные промпты, потоковая генерация, агенты, конвейер агентов.
2. Установить Ollama и загрузить модель `codellama:7b`.
3. Разработать консольное приложение на C# (`net10.0`), реализующее:
   - клиент REST API Ollama (`/api/tags`, `/api/generate`, `/api/chat`);
   - системные промпты;
   - потоковую генерацию (streaming);
   - интеллектуального агента с управлением контекстом;
   - конвейер из нескольких агентов;
   - демонстрационные сценарии A–D из методички;
   - offline-режим на случай отсутствия Ollama.
4. Проверить сборку и выполнение, зафиксировать результаты.
5. Подготовить `testing-guide.md` и `answers.md`.

## Выполненные работы

### 1. Проверка окружения

Команды:

```bash
dotnet --version
which ollama
curl -s http://localhost:11434/api/tags
uname -m
free -h
df -h /home
```

Результат:

- .NET SDK: `10.0.115`;
- Ollama изначально не установлена, порт `11434` не отвечал;
- архитектура `x86_64`, 8 ядер, 7 ГБ RAM, диск: свободно ~13 ГБ;
- дискретной GPU нет (используется CPU);
- `sudo` без пароля недоступен, поэтому Ollama установлена в домашний каталог.

### 2. Установка Ollama (без root)

Официальная ссылка `https://ollama.com/download/ollama-linux-amd64.tgz` в версии 0.40.21 перенаправляет на GitHub, где артефакт `.tgz` отсутствует (404). В релизе используется `.tar.zst`, поэтому скачан он:

```bash
curl -L -o /tmp/opencode/ollama-linux-amd64.tar.zst \
  https://github.com/ollama/ollama/releases/download/v0.40.21/ollama-linux-amd64.tar.zst

tar --zstd -xf /tmp/opencode/ollama-linux-amd64.tar.zst -C ~/.local

~/.local/bin/ollama --version
```

Результат:

```text
Warning: could not connect to a running Ollama instance
Warning: client version is 0.40.21
```

Установлены `~/.local/bin/ollama` и библиотеки `~/.local/lib/ollama`.

Запуск сервера:

```bash
OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama serve
```

Проверка:

```bash
curl -s http://127.0.0.1:11434/api/tags
```

Ответ: `{"models":[]}` — сервер работает, моделей пока нет.

### 3. Загрузка модели

```bash
OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama pull codellama:7b
OLLAMA_HOST=127.0.0.1:11434 ~/.local/bin/ollama list
```

Результат:

```text
NAME            ID              SIZE      MODIFIED
codellama:7b    8fdf8f752f6e    3.8 GB    ...
```

Проверка генерации через REST API:

```bash
curl -s http://127.0.0.1:11434/api/generate \
  -d '{"model":"codellama:7b","prompt":"Say OK","stream":false,
       "options":{"num_predict":8,"num_ctx":512}}'
```

Ответ содержал `"response":"\nOK"`, `"done":true`. Загрузка модели заняла ~27 с, скорость генерации на CPU — около 1–3 токенов/с (в зависимости от нагрузки и swap).

### 4. Структура проекта

```text
Lab11/
├── OllamaClient.csproj
├── Program.cs
├── Models/
│   └── OllamaModels.cs
├── Services/
│   └── OllamaApiClient.cs
├── Agents/
│   ├── Agent.cs
│   ├── CodeAssistantAgent.cs
│   ├── CodeReviewAgent.cs
│   ├── FactorialAgent.cs
│   └── AgentPipeline.cs
└── Demo/
    └── OfflineDemo.cs
```

### 5. Написанный код

#### `Lab11/OllamaClient.csproj`

- `net10.0`, `OutputType=Exe`, `ImplicitUsings`, `Nullable`;
- внешних NuGet-пакетов нет: `System.Text.Json` и `HttpClient` встроены в .NET.

#### `Lab11/Models/OllamaModels.cs`

DTO для REST API `System.Text.Json`:

- `ChatMessage` (`role`, `content`);
- `GenerateRequest`, `ChatRequest`, `OllamaOptions` (`temperature`, `num_predict`, `num_ctx`);
- `GenerateResponse`, `ChatResponse` (текст, `done`, длительности, `eval_count`);
- `OllamaModelInfo`, `TagsResponse` для `/api/tags`.

#### `Lab11/Services/OllamaApiClient.cs`

- адрес по умолчанию `http://localhost:11434`, поддерживается `OLLAMA_HOST`;
- `IsAvailableAsync` с таймаутом 3 с;
- `ListModelsAsync` — `GET /api/tags`;
- `GenerateAsync` — `POST /api/generate`, `stream=false`;
- `GenerateStreamAsync` — `POST /api/generate`, `stream=true`, построчное чтение NDJSON, `IAsyncEnumerable<string>`;
- `ChatAsync` / `ChatStreamAsync` — `POST /api/chat` с историей сообщений;
- обработка HTTP-ошибок через собственное исключение `OllamaException`;
- потоковые запросы используют `HttpCompletionOption.ResponseHeadersRead`, чтобы ответ не буферизовался целиком.

#### `Lab11/Agents/Agent.cs`

- `AgentConfig`: модель, системный промпт, `Temperature`, `MaxTokens`, `NumCtx`;
- `AgentContext`: история сообщений и словарь переменных;
- абстрактный `Agent`: хранит клиент, конфигурацию и контекст, добавляет системное сообщение;
- вспомогательные методы `ChatAndRememberAsync` и `ChatStreamAndRememberAsync` — добавляют вопрос и ответ в историю (управление контекстом, задание 5).

#### `Lab11/Agents/CodeAssistantAgent.cs`

- агент-помощник по коду, использует `ChatAndRememberAsync` и `ChatStreamAndRememberAsync`;
- благодаря истории второй вопрос учитывает первый ответ.

#### `Lab11/Agents/CodeReviewAgent.cs`

- формирует структурированный промпт ревью (качество, ошибки, производительность, безопасность, best practices);
- поддерживает потоковый режим.

#### `Lab11/Agents/FactorialAgent.cs`

- пример из методички: вычисление факториала через `/api/generate`;
- реализованы и обычный, и потоковый режимы.

#### `Lab11/Agents/AgentPipeline.cs`

- последовательный конвейер: выход предыдущего агента — вход следующего;
- логирование шагов и времени выполнения.

#### `Lab11/Program.cs`

- русскоязычный интерфейс, заголовок лабораторной;
- проверка подключения, вывод списка моделей, авто-выбор модели (`codellama:7b` → другие известные → первая);
- задание A — потоковая генерация кода с системным промптом;
- задание B — агент с контекстом (два связанных вопроса про Singleton);
- задание C — потоковое ревью кода с системным промптом;
- задание D — конвейер «генерация кода → ревью»;
- параметры командной строки: `--model`, `--task`, `--max-tokens`, `--url`, `--offline`, `--chat`, `--help`;
- при недоступной Ollama или отсутствии моделей автоматически запускается `OfflineDemo`.

#### `Lab11/Demo/OfflineDemo.cs`

- демонстрационные ответы для заданий A–D без обращения к Ollama;
- подсказки по установке и запуску сервера.

### 6. Сборка

```bash
dotnet build Lab11/OllamaClient.csproj
```

Результат:

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

### 7. Проверка offline-режима

```bash
dotnet run --project Lab11/OllamaClient.csproj -- --offline
```

Результат: код возврата `0`, вывод заголовка «ДЕМОНСТРАЦИОННЫЙ РЕЖИМ БЕЗ OLLAMA», задания A–D с подготовленными ответами. Проверено также, что при отсутствии моделей программа сама переходит в этот режим.

Проверка обработки ошибок:

```bash
dotnet run --project Lab11/OllamaClient.csproj -- --task z
```

Результат: код возврата `1`, сообщение «Некорректное значение для --task: «z». Допустимо: a, b, c, d, all.»

### 8. Запуск с реальной моделью

```bash
dotnet run --project Lab11/OllamaClient.csproj -- --max-tokens 128
```

Все четыре задания выполнены на реальной модели `codellama:7b`. Код возврата `0`.

Ключевые фрагменты вывода:

**Задание A — потоковая генерация кода:**

```text
Промпт: Напишите C# метод для поиска максимального элемента в массиве.
Ответ (потоковый вывод):

public static int FindMax(int[] arr)
{
    return arr.Max();
}
...
Статистика: 353 символов за 32.7 с (11 симв./с, первый фрагмент через 4.3 с).
```

**Задание B — агент с контекстом:**

```text
Сообщений в контексте агента: 5 (system + два вопроса + два ответа).
```

Второй ответ содержал тот же класс `Singleton`, уже с XML-комментариями на русском — контекст был учтён.

**Задание C — потоковое ревью кода:**

```text
1. Logical errors:
* The loop condition `i <= numbers.Length` should be `i < numbers.Length` to avoid
  an out-of-bounds exception ...
Статистика: 519 символов за 73.8 с (7 симв./с, первый фрагмент через 48.0 с).
```

Модель верно нашла главную ошибку (`i <= numbers.Length`). Ответ пришёл на английском — особенность `codellama`, которая лучше работает с английским; системный промпт и интерфейс приложения при этом русскоязычные.

**Задание D — конвейер агентов:**

```text
Агент 1/2 «Помощник по коду» обрабатывает запрос...
Агент 1 завершён за 38.9 с.
Агент 2/2 «Ревьюер кода» обрабатывает запрос...
Агент 2 завершён за 33.8 с.

Финальный результат конвейера (ревью кода):
1. Оценка качества кода: ...
```

Выводы по запуску:

- потоковая генерация работает: первые фрагменты приходят до завершения ответа (4–48 с в зависимости от загрузки модели и swap);
- агент действительно использует историю (второй ответ продолжает первый);
- конвейер последовательно передаёт сгенерированный код второму агенту;
- ответы обрезаются на `--max-tokens 128`, что ожидаемо и демонстрирует работу параметра `num_predict`;
- средняя скорость на CPU — 7–11 символов/с; узкое место — отсутствие GPU и нехватка RAM (модель 7B занимает ~4 ГБ при 7 ГБ ОЗУ).

### 9. Соответствие заданиям методички

| Требование | Статус | Где реализовано |
|---|---|---|
| Задание 1. Установка Ollama | Выполнено | Ollama 0.40.21 в `~/.local`, сервер на `127.0.0.1:11434` |
| Задание 1. Загрузка CodeLlama 7B | Выполнено | `ollama pull codellama:7b` (3.8 ГБ) |
| Задание 2. Клиент REST API | Выполнено | `Services/OllamaApiClient.cs` |
| Задание 2. Список моделей `/api/tags` | Выполнено | `ListModelsAsync` |
| Задание 2. Генерация `/api/generate` | Выполнено | `GenerateAsync`, `GenerateStreamAsync` |
| Задание 3. Системные промпты | Выполнено | `AgentConfig.SystemPrompt`, задания A и C |
| Задание 4. Потоковая генерация | Выполнено | `IAsyncEnumerable<string>` + `await foreach` |
| Задание 5. Агент с контекстом | Выполнено | `Agent`, `AgentContext`, `CodeAssistantAgent` |
| Задание 6. Конвейер агентов | Выполнено | `AgentPipeline`, задание D |
| Контрольные вопросы | Выполнено | `.opencode/lab-11/answers.md` |
| Руководство по тестированию | Выполнено | `.opencode/lab-11/testing-guide.md` |

## Проблемы и решения

1. **Ссылка на `.tgz` из методички отдаёт 404.** В релизе Ollama 0.40.21 Linux-артефакт называется `ollama-linux-amd64.tar.zst`. Решение: скачать `.tar.zst` и распаковать через `tar --zstd`.
2. **Нет прав root.** Установка выполнена в `~/.local`, сервер запускается от пользователя.
3. **Мало оперативной памяти (7 ГБ, из них свободно ~2–3 ГБ).** Модель 7B занимает ~4 ГБ, поэтому используется swap; генерация медленная (1–3 токена/с), загрузка модели ~30 с. Для ускорения ограничена длина ответа (`--max-tokens`) и контекст (`num_ctx`).
4. **Долгий первый фрагмент.** Первый запуск включает загрузку модели в память; в статистике это видно как большой интервал до первого фрагмента.
5. **Потоковый ответ буферизовался бы при обычном `PostAsync`.** Использован `SendAsync` с `HttpCompletionOption.ResponseHeadersRead`.

## Примечания

- Модель из методички `codellama:7b` загружена и реально используется; `deepseek-coder:6.7b` не загружалась, чтобы не расходовать диск и память — клиент поддерживает любую установленную модель и выбирает её по имени.
- Ответы модели не детерминированы и зависят от версии модели/параметров; в отчёте фиксируется структура вывода и факт успешной генерации.
- `git commit` и `git push` не выполнялись (по правилам `AGENTS.md` требуется отдельное разрешение).
