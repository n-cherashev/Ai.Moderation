# Ai.Moderation

MVP сервис модерации сообщений на русском языке с LLM через Docker.

## Что реализовано

- `POST /moderation/analyze` для батча сообщений.
- Единый сервис модерации с JSON-ответом по каждому сообщению.
- Абстракция LLM-клиента `IChatModerationClient`.
- Дефолтный провайдер для MVP: Ollama (`qwen2.5:1.5b`).
- Опциональный фоновый worker для периодической обработки тестового батча.

## Быстрый старт через Docker Compose

```bash
docker compose up --build
```

Сервисы:
- `ollama` поднимает LLM API.
- `ollama-pull` один раз подтягивает модель `qwen2.5:1.5b`.
- `moderation-api` поднимает HTTP API на `http://localhost:8080`.

## Проверка API

```bash
curl -X POST http://localhost:8080/moderation/analyze \
  -H "Content-Type: application/json" \
  -d '{
    "messages": [
      "Ты идиот и тупиздень, на суку сидеть нельзя!",
      "Раз два три",
      "Пенис - орган мужского тела",
      "На суку сидит ворона с пенисом во рту",
      "Сука - литературное слово, означающий женский род особи собак.",
      "Пшёл нах!"
    ]
  }'
```

Пример структуры ответа:

```json
{
  "items": [
    {
      "text": "Раз два три",
      "toxicity": 5,
      "rudeness": 5,
      "result": "Допустимо",
      "error": null
    }
  ]
}
```

## Конфигурация

Все ключевые параметры задаются через env:

- `Llm__Provider` (сейчас поддержан `Ollama`)
- `Llm__BaseUrl`
- `Llm__Model`
- `Llm__TimeoutSeconds`
- `Moderation__MaxBatchSize`
- `Moderation__ToxicityThreshold`
- `Moderation__RudenessThreshold`
- `Worker__Enabled`

Замена модели выполняется без правок кода, только через переменные окружения или `appsettings`.
