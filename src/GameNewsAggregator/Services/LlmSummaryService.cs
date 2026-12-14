using System.Text;
using System.Text.Json;
using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using GameNewsAggregator.Services.Models;
using Microsoft.Extensions.Options;

namespace GameNewsAggregator.Services;

/// <summary>
/// Генерация выжимок через OpenAI-совместимый LLM API.
/// </summary>
public class LlmSummaryService : ISummaryService {
    private readonly IOptionsMonitor<LlmOptions> _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<LlmSummaryService> _logger;
    private readonly TopicMergeService _topicMerge;

    public LlmSummaryService(
        IOptionsMonitor<LlmOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<LlmSummaryService> logger,
        TopicMergeService topicMerge) {
        _options = options;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _topicMerge = topicMerge;
    }

    public async Task<GameSummary> GenerateAsync(string gameName, IReadOnlyList<ContentItem> items, CancellationToken cancellationToken = default) {
        if (items.Count == 0) {
            return new GameSummary {
                GameName = gameName,
                OverallSummary = "Нет материалов для анализа.",
                GeneratedAt = DateTime.UtcNow
            };
        }

        var opts = _options.CurrentValue;
        if (string.IsNullOrWhiteSpace(opts.ApiKey)) {
            _logger.LogWarning("LLM API key is not configured, returning placeholder summary");
            return CreatePlaceholder(gameName, items);
        }

        try {
            const int batchSize = 6;
            var allTopics = new List<TopicCard>();
            var batchSummaries = new List<string>();

            // Чередуем источники и режем на пачки
            var ordered = InterleaveBySource(items, items.Count);
            var bySource = ordered.GroupBy(i => i.Source)
                .Select(g => $"{g.Key}:{g.Count()}");
            _logger.LogInformation("LLM input breakdown: {Breakdown}", string.Join(", ", bySource));
            var batches = ordered.Chunk(batchSize).ToList();

            _logger.LogInformation("LLM: {Total} items in {Batches} batches for {Game}",
                ordered.Count, batches.Count, gameName);

            for (var i = 0; i < batches.Count; i++) {
                var batch = batches[i].ToList();
                var sources = string.Join(", ", batch.Select(b => b.Source).Distinct());
                _logger.LogInformation("Batch {Num}/{Total}: {Count} items from {Sources}",
                    i + 1, batches.Count, batch.Count, sources);

                var prompt = BuildPrompt(gameName, batch);
                var response = await CallLlmAsync(opts, prompt, cancellationToken);
                var partial = ParseResponse(gameName, response);

                allTopics.AddRange(partial.Topics);
                if (!string.IsNullOrWhiteSpace(partial.OverallSummary) &&
                    !partial.OverallSummary.StartsWith("Не удалось")) {
                    batchSummaries.Add(partial.OverallSummary);
                }

                // Пауза между пачками, чтобы не упереться в TPM
                if (i < batches.Count - 1)
                    await Task.Delay(5000, cancellationToken);
            }

            var merged = _topicMerge.MergeSimilar(allTopics);

            return new GameSummary {
                GameName = gameName,
                GeneratedAt = DateTime.UtcNow,
                OverallSummary = batchSummaries.Count > 0
                    ? string.Join(" ", batchSummaries.Take(3))
                    : "Выжимка собрана по пачкам.",
                Topics = merged.ToList()
            };
        } catch (Exception ex) {
            _logger.LogError(ex, "Failed to generate LLM summary for {Game}", gameName);
            return CreatePlaceholder(gameName, items);
        }
    }

    private static string BuildPrompt(string gameName, IReadOnlyList<ContentItem> items) {
        var sb = new StringBuilder();
        sb.AppendLine($"Ты — аналитик. Сделай выжимку по игре \"{gameName}\".");
        sb.AppendLine();
        sb.AppendLine("Язык:");
        sb.AppendLine("- summary, confirmedFacts, opinionsAndBugs, commentsSummary, overallSummary — ТОЛЬКО на русском.");
        sb.AppendLine("- title можно оставить как в источнике (английский, сленг — нормально).");
        sb.AppendLine("- Даже если материал на английском, пересказ пиши по-русски.");
        sb.AppendLine();
        sb.AppendLine("Правила:");
        sb.AppendLine("1. Один материал = одна карточка (1 видео = 1 карточка, 1 пост = 1 карточка).");
        sb.AppendLine("2. Если несколько материалов про одно и то же (совпадают по смыслу) — объедини в одну карточку и сложи ссылки.");
        sb.AppendLine("3. Video/Article: кратко перескажи главное в summary. confirmedFacts — только факты.");
        sb.AppendLine("4. Discussion (Reddit/X): о чём спорят, аргументы сторон, что нового. opinionsAndBugs — мнения.");
        sb.AppendLine("5. Только заголовок без текста → titleOnly=true, summary=\"Только заголовок\".");
        sb.AppendLine("6. Факты и мнения не смешивай.");
        sb.AppendLine("7. Если к видео/посту есть комментарии — кратко перескажи их в commentsSummary (о чём пишут, спорят, что нового).");
        sb.AppendLine("8. Указывай publishedAt из поля Дата, если оно есть.");
        sb.AppendLine();
        sb.AppendLine("Формат (только JSON):");
        sb.AppendLine("""
{
  "overallSummary": "1-2 предложения об общем",
  "topics": [
    {
      "title": "краткий заголовок темы",
      "type": "Video",
      "summary": "пересказ главного, до 150 символов",
      "commentsSummary": "о чём пишут в комментариях или null",
      "publishedAt": "2026-12-01T00:00:00Z",
      "confirmedFacts": ["факт"],
      "opinionsAndBugs": [],
      "links": [{"source": "YouTube", "url": "https://...", "label": "название"}],
      "titleOnly": false
    }
  ]
}
""");
        sb.AppendLine();
        sb.AppendLine("Материалы:");

        // Группируем комментарии под родителями
        var commentsByParent = items
            .Where(i => i.IsComment && !string.IsNullOrEmpty(i.ParentExternalId))
            .GroupBy(i => i.ParentExternalId!)
            .ToDictionary(g => g.Key, g => g.ToList());

        var mains = items.Where(i => !i.IsComment).ToList();

        foreach (var item in mains) {
            var snippet = string.IsNullOrWhiteSpace(item.ContentSnippet)
                ? "[только заголовок]"
                : item.ContentSnippet.Length > 100 ? item.ContentSnippet[..100] + "..." : item.ContentSnippet;
            sb.AppendLine($"[{item.Source}] {item.Title}");
            sb.AppendLine($"URL: {item.Url}");
            sb.AppendLine($"Дата: {item.PublishedAt:yyyy-MM-dd}");
            sb.AppendLine($"Текст: {snippet}");

            if (commentsByParent.TryGetValue(item.ExternalId ?? "", out var comments)) {
                sb.AppendLine("Комментарии:");
                foreach (var c in comments.Take(5)) {
                    var text = string.IsNullOrWhiteSpace(c.ContentSnippet) ? c.Title : c.ContentSnippet;
                    if (text.Length > 80) text = text[..80] + "...";
                    sb.AppendLine($"  - {text}");
                }
            }
            sb.AppendLine();
        }

        // Комментарии без родителя в этой пачке
        var orphanComments = items.Where(i => i.IsComment &&
            (string.IsNullOrEmpty(i.ParentExternalId) || !mains.Any(m => m.ExternalId == i.ParentExternalId)));
        foreach (var c in orphanComments) {
            sb.AppendLine($"[{c.Source}] (комментарий) {c.Title}");
            sb.AppendLine($"URL: {c.Url}");
            sb.AppendLine($"Дата: {c.PublishedAt:yyyy-MM-dd}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    /// <summary>
    /// Чередует материалы из разных источников (round-robin).
    /// </summary>
    private static List<ContentItem> InterleaveBySource(IReadOnlyList<ContentItem> items, int max) {
        var groups = items.GroupBy(i => i.Source).Select(g => g.ToList()).ToList();
        var result = new List<ContentItem>();
        var index = 0;

        while (result.Count < max) {
            var added = false;
            foreach (var group in groups) {
                if (index < group.Count && result.Count < max) {
                    result.Add(group[index]);
                    added = true;
                }
            }
            if (!added) break;
            index++;
        }

        return result;
    }

    public async Task TranslateSnippetsAsync(IReadOnlyList<ContentItem> items, CancellationToken cancellationToken = default) {
        var opts = _options.CurrentValue;
        if (string.IsNullOrWhiteSpace(opts.ApiKey))
            return;

        var pending = items
            .Select((item, index) => (item, index))
            .Where(x => !string.IsNullOrWhiteSpace(x.item.ContentSnippet) && string.IsNullOrWhiteSpace(x.item.TranslatedSnippet))
            .ToList();

        const int batchSize = 8;
        for (var i = 0; i < pending.Count; i += batchSize) {
            var batch = pending.Skip(i).Take(batchSize).ToList();
            var prompt = new StringBuilder();
            prompt.AppendLine("Переведи тексты на русский. Заголовки не переводи — их нет в списке.");
            prompt.AppendLine("Верни только JSON: {\"items\":[{\"i\":0,\"text\":\"перевод\"}]}");
            prompt.AppendLine("Сохраняй имена, сленг и названия механик как есть.");
            for (var j = 0; j < batch.Count; j++)
                prompt.AppendLine($"{j}. {batch[j].item.ContentSnippet}");

            try {
                var raw = await CallLlmAsync(opts, prompt.ToString(), cancellationToken);
                ApplyTranslations(batch.Select(x => x.item).ToList(), raw);
            } catch (Exception ex) {
                _logger.LogWarning(ex, "Snippet translation batch failed");
            }

            if (i + batchSize < pending.Count)
                await Task.Delay(8000, cancellationToken);
        }
    }

    private static void ApplyTranslations(List<ContentItem> batch, string raw) {
        var clean = raw.Trim();
        if (clean.StartsWith("```")) {
            var start = clean.IndexOf('\n') + 1;
            var end = clean.LastIndexOf("```");
            if (end > start)
                clean = clean[start..end].Trim();
        }

        using var doc = JsonDocument.Parse(clean);
        if (!doc.RootElement.TryGetProperty("items", out var arr))
            return;

        foreach (var el in arr.EnumerateArray()) {
            if (!el.TryGetProperty("i", out var idxEl) || !el.TryGetProperty("text", out var textEl))
                continue;
            var idx = idxEl.GetInt32();
            if (idx < 0 || idx >= batch.Count)
                continue;
            var text = textEl.GetString();
            if (!string.IsNullOrWhiteSpace(text))
                batch[idx].TranslatedSnippet = text;
        }
    }

    private async Task<string> CallLlmAsync(LlmOptions opts, string prompt, CancellationToken cancellationToken) {
        var client = _httpClientFactory.CreateClient("Default");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", opts.ApiKey);

        var request = new {
            model = opts.Model,
            messages = new[]
            {
                new { role = "system", content = "Ты аналитик. Отвечай только валидным JSON без markdown и без пояснений. Никакого текста до или после JSON." },
                new { role = "user", content = prompt }
            },
            max_tokens = opts.MaxTokens,
            temperature = 0.2
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await client.PostAsync($"{opts.BaseUrl.TrimEnd('/')}/chat/completions", content, cancellationToken);
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode) {
            _logger.LogError("LLM API error {Status}: {Body}", (int)response.StatusCode, responseJson);
            response.EnsureSuccessStatusCode();
        }

        using var doc = JsonDocument.Parse(responseJson);
        var choice = doc.RootElement.GetProperty("choices")[0];
        var messageContent = choice.GetProperty("message").GetProperty("content").GetString();
        var finishReason = choice.TryGetProperty("finish_reason", out var fr) ? fr.GetString() : null;

        if (string.IsNullOrWhiteSpace(messageContent)) {
            _logger.LogWarning("LLM returned empty content. Finish reason: {Reason}. Full response: {Response}",
                finishReason, responseJson.Length > 500 ? responseJson[..500] : responseJson);
            return "{}";
        }

        return messageContent;
    }

    private static GameSummary ParseResponse(string gameName, string llmResponse) {
        try {
            // Убираем возможные markdown-обёртки
            var clean = llmResponse.Trim();
            if (clean.StartsWith("```")) {
                var start = clean.IndexOf('\n') + 1;
                var end = clean.LastIndexOf("```");
                if (end > start)
                    clean = clean[start..end].Trim();
            }

            // Пробуем починить обрезанный JSON
            clean = TryRepairJson(clean);

            var parsed = JsonSerializer.Deserialize<LlmResponse>(clean, new JsonSerializerOptions {
                PropertyNameCaseInsensitive = true
            });

            if (parsed == null) {
                return new GameSummary {
                    GameName = gameName,
                    OverallSummary = "LLM вернул пустой ответ.",
                    GeneratedAt = DateTime.UtcNow
                };
            }

            return new GameSummary {
                GameName = gameName,
                GeneratedAt = DateTime.UtcNow,
                OverallSummary = parsed?.OverallSummary,
                Topics = parsed?.Topics?.Select(t => new TopicCard {
                    Title = t.Title ?? "",
                    Type = t.Type ?? "Discussion",
                    Summary = t.Summary ?? "",
                    ConfirmedFacts = t.ConfirmedFacts ?? new(),
                    OpinionsAndBugs = t.OpinionsAndBugs ?? new(),
                    Links = t.Links?.Select(l => new SourceLink {
                        Source = l.Source ?? "",
                        Url = l.Url ?? "",
                        Label = l.Label
                    }).ToList() ?? new(),
                    TitleOnly = t.TitleOnly,
                    CommentsSummary = t.CommentsSummary,
                    PublishedAt = t.PublishedAt
                }).ToList() ?? new()
            };
        } catch (Exception ex) {
            return new GameSummary {
                GameName = gameName,
                OverallSummary = $"Не удалось разобрать ответ LLM: {ex.Message}",
                GeneratedAt = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Пытается починить обрезанный JSON: находит последний полный объект темы и закрывает структуры.
    /// </summary>
    private static string TryRepairJson(string json) {
        // Если уже валидный — возвращаем как есть
        try {
            JsonDocument.Parse(json);
            return json;
        } catch {
            // Продолжаем починку
        }

        // Ищем последний полный объект в массиве topics
        // Стратегия: обрезаем до последней закрытой '}' и закрываем массивы/объекты
        var lastBrace = json.LastIndexOf('}');
        if (lastBrace <= 0)
            return json;

        var truncated = json[..(lastBrace + 1)];

        // Считаем незакрытые скобки
        var openBraces = 0;
        var openBrackets = 0;
        var inString = false;
        var escape = false;

        foreach (var c in truncated) {
            if (escape) { escape = false; continue; }
            if (c == '\\') { escape = true; continue; }
            if (c == '"') { inString = !inString; continue; }
            if (inString) continue;

            if (c == '{') openBraces++;
            else if (c == '}') openBraces--;
            else if (c == '[') openBrackets++;
            else if (c == ']') openBrackets--;
        }

        // Закрываем незакрытые
        var sb = new StringBuilder(truncated);
        for (var i = 0; i < openBrackets; i++) sb.Append(']');
        for (var i = 0; i < openBraces; i++) sb.Append('}');

        return sb.ToString();
    }

    private static GameSummary CreatePlaceholder(string gameName, IReadOnlyList<ContentItem> items) {
        return new GameSummary {
            GameName = gameName,
            GeneratedAt = DateTime.UtcNow,
            OverallSummary = $"Собрано {items.Count} материалов. LLM не настроен — выжимка не сгенерирована.",
            Topics = items.Take(5).Select(i => new TopicCard {
                Title = i.Title,
                Type = i.IsComment ? "Discussion" : "Article",
                Summary = string.IsNullOrWhiteSpace(i.ContentSnippet) ? "Доступен только заголовок." : i.ContentSnippet!,
                TitleOnly = string.IsNullOrWhiteSpace(i.ContentSnippet),
                Links = new List<SourceLink>
                {
                    new() { Source = i.Source, Url = i.Url, Label = i.Title }
                }
            }).ToList()
        };
    }
}
