# GameNewsAggregator

Микросервис сбора игрового контента из открытых источников (YouTube, Reddit, RSS/блоги).

## Текущий статус

- Скелет проекта на .NET 10
- Swagger + XML-документация
- Адаптеры источников (RSS, YouTube, Reddit, X)
- Фильтрация по вариантам названия игры
- Дедупликация
- Постоянное хранилище (SQLite)
- Retry-политика (Polly)
- Сбор комментариев YouTube
- Улучшенный детектор репостов (Jaccard + Levenshtein)
- LLM-выжимки (для фронтенда)
- Ежедневный background-сервис
- Endpoints для ручного сбора и получения данных

## Где задаётся фильтр поиска (игра + варианты)

Секция **`Games`** в `appsettings.json`:

```json
"Games": {
  "Games": [
    {
      "Name": "Butcher Hero",
      "Variants": ["Butcher Hero", "ButcherHero", "Multicast Butcher Hero"],
      "Keywords": ["multicast games", "multicast"]
    }
  ]
}
```

Адаптеры берут варианты из этой конфигурации и ищут по любому из них.

## Официальные источники и фильтр репостов

В той же секции `Games` можно указать официальные каналы:

```json
"OfficialSources": [
  {
    "Type": "YouTube",
    "Identifier": "MulticastGames",
    "DisplayName": "Multicast Games Official"
  },
  {
    "Type": "Domain",
    "Identifier": "multicastgames.com"
  }
]
```

- Официальные материалы используются **только как эталон**.
- В итоговый результат они **не попадают**.
- Выдаётся только уникальный контент от сторонних авторов.
- Чистые репосты официального контента (почти идентичный заголовок и текст без добавлений) отсекаются.

## YouTube

Для работы YouTube-адаптера нужен бесплатный API-ключ YouTube Data API v3.

1. Создайте проект в [Google Cloud Console](https://console.cloud.google.com/)
2. Включите YouTube Data API v3
3. Создайте API-ключ
4. Вставьте его в `appsettings.json` → `Sources:YouTube:ApiKey`

Квота по умолчанию: 10 000 единиц/день. Один поиск (`search.list`) = 100 единиц.

## Reddit

Используется бесплатный Arctic Shift API (без ключа).  
Список сабреддитов задаётся в `appsettings.json` → `Sources:Reddit:Subreddits`.

Поиск идёт по вариантам названия игры из секции `Games`.

## X (Twitter)

Адаптер реализован, но **по умолчанию отключён** (`"Enabled": false`).  
Требует Bearer Token X API v2 (платный доступ, ~$0.005 за пост).

Для включения:
1. Получите Bearer Token в [X Developer Portal](https://developer.x.com/)
2. Вставьте в `Sources:X:ApiKey`
3. Установите `"Enabled": true`

## Комментарии

- **Reddit**: собираются свежие комментарии по ключевым словам в заданных сабреддитах.
- **X**: ответы помечаются как комментарии (`IsComment = true`).
- В `ContentItem` добавлены поля `IsComment`, `ParentExternalId`, `ThreadUrl`.

## Белый список игр

Поиск разрешён **только** по играм из секции `Games` в `appsettings.json`.

- `GET /games` — список разрешённых игр.
- Запрос по игре не из списка возвращает `400 Bad Request`.

## Кэширование

- Данные по игре кэшируются после сбора.
- `GET /content/{gameName}` возвращает кэш, если данные собраны **сегодня** (UTC).
- `GET /content/{gameName}?force=true` — принудительное обновление.
- `POST /collect/{gameName}` — всегда принудительный сбор.

## Хранение

Используется **SQLite** (`gamenews.db` в корне проекта).  
При первом запуске база создаётся автоматически.

## Retry

HTTP-запросы к внешним API выполняются с политикой повторных попыток (Polly):  
до 3 попыток с экспоненциальной задержкой при временных ошибках и 429.

## Комментарии YouTube

Для первых 5 найденных видео дополнительно собираются последние комментарии  
(через `commentThreads.list`, стоимость 1 единица квоты на видео).

## Тесты

```bash
cd tests/GameNewsAggregator.Tests
dotnet test
```

## Выжимки (LLM)

Основной endpoint для фронтенда: `GET /summary/{gameName}`

При запросе:
- Если выжимка за сегодня есть в кэше — возвращается из кэша.
- Если нет или `?force=true` — выполняется полный цикл:
  1. Сбор данных
  2. Кэширование контента
  3. Генерация выжимки через LLM
  4. Кэширование выжимки
  5. Возврат выжимки

### Формат выжимки

- **Статьи/ролики**: краткий пересказ главного на русском.
- **Обсуждения Reddit/X**: о чём спорят, аргументы сторон, что нового.
- Одна тема на нескольких площадках → одна карточка со всеми ссылками.
- Мнения и баги отделены от подтверждённых фактов.
- Если только заголовок — `titleOnly: true`.

### Настройка LLM (Groq)

В `appsettings.json`:

```json
"Llm": {
  "BaseUrl": "https://api.groq.com/openai/v1",
  "ApiKey": "gsk_...",
  "Model": "openai/gpt-oss-20b",
  "MaxTokens": 2000
}
```

Получить ключ: [console.groq.com](https://console.groq.com/) → API Keys.

**Free tier модели (декабрь 2026):**
- `openai/gpt-oss-20b` — быстрая (по умолчанию)
- `openai/gpt-oss-120b` — качественнее
- `qwen/qwen3.8-27b`

`llama-3.3-70b-versatile` и `llama-3.1-8b-instant` теперь Enterprise.

## API (Controllers + MediatR)

| Метод | URL | Описание |
|-------|-----|----------|
| GET | `/api/summary/{gameName}` | Выжимка (кэш или полный цикл). `?force=true` — принудительно |
| POST | `/api/collect/{gameName}` | Принудительный сбор + выжимка |
| GET | `/api/content/{gameName}` | Сырые материалы (отладка) |
| GET | `/api/games` | Белый список игр |

## Запуск

```bash
cd src/GameNewsAggregator
dotnet run
```

Swagger UI: `http://localhost:5000/swagger`
