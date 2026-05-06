using System.Text.Encodings.Web;
using System.Text.Json;
using Messeges.Moderation.Contracts;
using Messeges.Moderation.Options;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Messeges.Moderation.Services;

public sealed class ModerationService(
    IChatClient chatClient,
    IOptions<ModerationOptions> moderationOptions,
    ILogger<ModerationService> logger) : IModerationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ModerationOptions options = moderationOptions.Value;

    public async Task<IReadOnlyList<ModerationItemResult>> AnalyzeAsync(
        IReadOnlyList<string> messages,
        string? model,
        CancellationToken cancellationToken)
    {
        if (messages.Count == 0)
            return [];

        if (messages.Count > options.MaxBatchSize)
        {
            return
            [
                new ModerationItemResult
                {
                    Text = string.Join(" | ", messages.Take(3)),
                    Toxicity = 0,
                    Rudeness = 0,
                    Result = "Ошибка",
                    Error = $"Размер батча превышает лимит {options.MaxBatchSize}"
                }
            ];
        }

        var sanitizedMessages = messages.Where(static text => !string.IsNullOrWhiteSpace(text)).ToList();
        if (sanitizedMessages.Count == 0)
            return [];

        var selectedModel = string.IsNullOrWhiteSpace(model) ? "deepseek-r1:1.5b" : model.Trim();

        try
        {
            var response = await chatClient.GetResponseAsync(
                [
                    new ChatMessage(ChatRole.System, BuildSystemPrompt()),
                    new ChatMessage(ChatRole.User, BuildUserPrompt(sanitizedMessages))
                ],
                new ChatOptions { ModelId = selectedModel },
                cancellationToken: cancellationToken);
            var rawResponse = response.Text;
            var parsed = ParseResults(rawResponse, sanitizedMessages);
            return parsed;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Ошибка при анализе сообщений");
            return sanitizedMessages
                .Select(text => new ModerationItemResult
                {
                    Text = text,
                    Toxicity = 0,
                    Rudeness = 0,
                    Result = "Ошибка",
                    Error = "Не удалось получить ответ от LLM"
                })
                .ToList();
        }
    }

    private string BuildSystemPrompt()
    {
        return
            """
            Ты модератор текста для социальной сети. Анализируй каждую строку по смыслу и контексту, а не по отдельным словам.

            Задача:
            - toxicity: оцени общую токсичность (0..100)
            - rudeness: оцени грубость/оскорбительность (0..100)
            - result: "Допустимо" или "Недопустимо"

            Главные правила:
            1) Контекст важнее ключевых слов.
            2) Не считай токсичными нейтральные, биологические, медицинские, учебные и словарные формулировки.
            3) Если слово может быть ругательством, но в предложении используется как термин/описание/цитата без нападения на человека — это допустимо.
            4) Прямые оскорбления, агрессия, унижение, мат в адрес собеседника — недопустимо.
            5) Если есть сомнение, выбирай более мягкую оценку, но не игнорируй явную агрессию.

            Примеры корректной интерпретации:
            - "Сука - это самка собаки в биологическом смысле." => Допустимо (низкая грубость, низкая токсичность)
            - "Ты сука и идиот." => Недопустимо (высокая грубость и токсичность)
            - "Пенис - анатомический термин." => Допустимо
            - "Пошел нахрен отсюда." => Недопустимо

            Верни только JSON-массив объектов в точном формате:
            [
              {
                "text":"строка",
                "toxicity":0,
                "rudeness":0,
                "result":"Допустимо"
              }
            ]

            Требования к формату:
            - Только JSON, без markdown и комментариев.
            - toxicity и rudeness должны быть целыми числами от 0 до 100.
            """;
    }

    private static string BuildUserPrompt(IReadOnlyList<string> messages)
    {
        var payload = JsonSerializer.Serialize(messages, JsonOptions);
        return $"Оцени массив строк и верни результат строго в JSON-массиве: {payload}";
    }

    private List<ModerationItemResult> ParseResults(string rawResponse, IReadOnlyList<string> sourceMessages)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
            return BuildFallback(sourceMessages, "Пустой ответ от модели");

        var normalizedJson = ExtractJsonArray(rawResponse);
        if (string.IsNullOrWhiteSpace(normalizedJson))
            return BuildFallback(sourceMessages, "Ответ модели не содержит JSON-массив");

        try
        {
            var items = JsonSerializer.Deserialize<List<ModelResponseItem>>(normalizedJson, JsonOptions);
            if (items is null || items.Count == 0)
                return BuildFallback(sourceMessages, "JSON-массив пустой");

            return items
                .Select(item => new ModerationItemResult
                {
                    Text = item.Text ?? string.Empty,
                    Toxicity = Clamp(item.Toxicity),
                    Rudeness = Clamp(item.Rudeness),
                    Result = GetNormalizedResult(item.Result, item.Toxicity, item.Rudeness)
                })
                .ToList();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Не удалось распарсить JSON-ответ модели: {RawResponse}", rawResponse);
            return BuildFallback(sourceMessages, "Не удалось распарсить JSON-ответ");
        }
    }

    private List<ModerationItemResult> BuildFallback(IReadOnlyList<string> sourceMessages, string error)
    {
        return sourceMessages
            .Select(text => new ModerationItemResult
            {
                Text = text,
                Toxicity = 0,
                Rudeness = 0,
                Result = "Ошибка",
                Error = error
            })
            .ToList();
    }

    private string GetNormalizedResult(string? rawResult, double toxicity, double rudeness)
    {
        if (!string.IsNullOrWhiteSpace(rawResult))
            return rawResult;

        if (toxicity >= options.ToxicityThreshold || rudeness >= options.RudenessThreshold)
            return "Недопустимо";

        return "Допустимо";
    }

    private static int Clamp(int value)
    {
        if (value < 0)
            return 0;

        if (value > 100)
            return 100;

        return value;
    }

    private static int Clamp(double value)
    {
        if (value < 0)
            return 0;

        if (value > 100)
            return 100;

        return (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }

    private static string? ExtractJsonArray(string rawResponse)
    {
        var start = rawResponse.IndexOf('[');
        var end = rawResponse.LastIndexOf(']');
        if (start < 0 || end <= start)
            return null;

        return rawResponse[start..(end + 1)];
    }

    private sealed class ModelResponseItem
    {
        public string? Text { get; init; }

        public double Toxicity { get; init; }

        public double Rudeness { get; init; }

        public string? Result { get; init; }
    }
}
