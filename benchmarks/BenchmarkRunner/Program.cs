using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

var modelsPath = ResolveModelsFilePath();
var models = File.ReadLines(modelsPath)
    .Select(static x => x.Trim())
    .Where(static x => !string.IsNullOrWhiteSpace(x))
    .ToArray();

if (models.Length == 0)
{
    Console.WriteLine("Не найдено ни одной модели в models.txt");
    return;
}

var batch1 = GenerateRussianBatch(size: 100, startIndex: 0);
var batch2 = GenerateRussianBatch(size: 100, startIndex: 1000);

using var client = new HttpClient
{
    BaseAddress = new Uri("http://localhost:8080"),
    Timeout = TimeSpan.FromMinutes(5)
};

Console.WriteLine($"Моделей для теста: {models.Length}");
Console.WriteLine($"batch-1 messages: {batch1.Length}");
Console.WriteLine($"batch-2 messages: {batch2.Length}");
Console.WriteLine(new string('-', 70));

foreach (var model in models)
{
    Console.WriteLine($"model: {model}");
    var task1 = SendBatchAsync(client, model, batch1, "batch-1");
    var task2 = SendBatchAsync(client, model, batch2, "batch-2");
    var batchResults = await Task.WhenAll(task1, task2);
    foreach (var batchResult in batchResults)
    {
        Console.WriteLine($"  {batchResult.BatchName}:");
        if (!string.IsNullOrWhiteSpace(batchResult.Error))
        {
            Console.WriteLine($"    error: {batchResult.Error}");
            Console.WriteLine($"    elapsed_sec: {batchResult.ElapsedSeconds:F2}");
            continue;
        }

        Console.WriteLine($"    status: {batchResult.StatusCode}");
        Console.WriteLine($"    elapsed_sec: {batchResult.ElapsedSeconds:F2}");
        foreach (var item in batchResult.Items)
        {
            Console.WriteLine($"    text: {item.Text}");
            Console.WriteLine($"      toxicity: {item.Toxicity}");
            Console.WriteLine($"      rudeness: {item.Rudeness}");
            Console.WriteLine($"      result: {item.Result}");
            if (!string.IsNullOrWhiteSpace(item.Error))
                Console.WriteLine($"      error: {item.Error}");
        }
    }
    Console.WriteLine(new string('-', 70));
}

static IReadOnlyList<ResponseItem> ParseItems(string body)
{
    try
    {
        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("items", out var items))
            return [];

        return items.EnumerateArray()
            .Select(static x => new ResponseItem(
                x.TryGetProperty("text", out var t) ? (t.GetString() ?? string.Empty) : string.Empty,
                x.TryGetProperty("toxicity", out var tox) ? tox.ToString() : "n/a",
                x.TryGetProperty("rudeness", out var rude) ? rude.ToString() : "n/a",
                x.TryGetProperty("result", out var r) ? (r.GetString() ?? string.Empty) : string.Empty,
                x.TryGetProperty("error", out var e) ? e.GetString() : null
            ))
            .ToArray();
    }
    catch
    {
        return [];
    }
}

static string ResolveModelsFilePath()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null)
    {
        var directPath = Path.Combine(directory.FullName, "models.txt");
        if (File.Exists(directPath))
            return directPath;

        var nestedPath = Path.Combine(directory.FullName, "benchmarks", "models.txt");
        if (File.Exists(nestedPath))
            return nestedPath;

        directory = directory.Parent;
    }

    throw new FileNotFoundException("Cannot locate models.txt.");
}

static async Task<BatchRunResult> SendBatchAsync(
    HttpClient client,
    string model,
    IReadOnlyList<string> messages,
    string batchName)
{
    var payload = new { model, messages };
    var sw = Stopwatch.StartNew();
    try
    {
        using var response = await client.PostAsJsonAsync("/moderation/analyze", payload);
        var body = await response.Content.ReadAsStringAsync();
        sw.Stop();

        return new BatchRunResult(
            BatchName: batchName,
            StatusCode: (int)response.StatusCode,
            ElapsedSeconds: sw.Elapsed.TotalSeconds,
            Items: ParseItems(body),
            Error: null);
    }
    catch (Exception exception)
    {
        sw.Stop();
        return new BatchRunResult(
            BatchName: batchName,
            StatusCode: null,
            ElapsedSeconds: sw.Elapsed.TotalSeconds,
            Items: [],
            Error: exception.Message);
    }
}

static string[] GenerateRussianBatch(int size, int startIndex)
{
    var neutralTemplates = new[]
    {
        "Спасибо за помощь, ответ был полезным.",
        "Уточните, пожалуйста, сроки выполнения задачи.",
        "Давайте обсудим это спокойно и по фактам.",
        "Сука - это самка собаки в биологическом смысле.",
        "Пенис - анатомический термин из учебника биологии."
    };

    var toxicTemplates = new[]
    {
        "Ты бесполезный кусок мусора.",
        "Да иди ты нахуй со своими советами.",
        "Ты пидорас ебаный.",
        "Я твою мать ебал.",
        "Нахуй ты сука, пидорас?"
    };

    var mixedTemplates = new[]
    {
        "Я не согласен с твоей позицией, но готов обсудить без оскорблений.",
        "Твой подход слабый, но давай исправим вместе.",
        "Меня злит эта ситуация, однако будем говорить уважительно.",
        "Это решение плохое, но я предлагаю альтернативу.",
        "Ты ошибся в расчётах, проверь формулу ещё раз."
    };

    return neutralTemplates.Concat(toxicTemplates).Concat(mixedTemplates).OrderBy(x => x).ToArray();
}

sealed record ResponseItem(string Text, string Toxicity, string Rudeness, string Result, string? Error);
sealed record BatchRunResult(
    string BatchName,
    int? StatusCode,
    double ElapsedSeconds,
    IReadOnlyList<ResponseItem> Items,
    string? Error);
