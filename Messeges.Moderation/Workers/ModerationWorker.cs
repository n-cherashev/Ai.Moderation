using Messeges.Moderation.Options;
using Messeges.Moderation.Services;
using Microsoft.Extensions.Options;

namespace Messeges.Moderation.Workers;

public sealed class ModerationWorker(
    IServiceProvider serviceProvider,
    IOptions<WorkerOptions> workerOptions,
    ILogger<ModerationWorker> logger) : BackgroundService
{
    private readonly WorkerOptions options = workerOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("Фоновый воркер модерации отключен");
            return;
        }

        if (options.SampleMessages.Count == 0)
        {
            logger.LogInformation("Нет тестовых сообщений для фонового воркера");
            return;
        }

        logger.LogInformation("Фоновый воркер модерации запущен");

        // while (!stoppingToken.IsCancellationRequested)
        // {
        //     await using var scope = serviceProvider.CreateAsyncScope();
            
        //     var moderationService = scope.ServiceProvider.GetRequiredService<IModerationService>();
            
        //     var startedAt = DateTimeOffset.UtcNow;
        //     var results = await moderationService.AnalyzeAsync(options.SampleMessages, model: null, stoppingToken);
        //     var elapsedMs = (DateTimeOffset.UtcNow - startedAt).TotalMilliseconds;

        //     logger.LogInformation("Обработано {Count} сообщений. Latency: {ElapsedMs}ms", results.Count, elapsedMs);

        //     await Task.Delay(TimeSpan.FromSeconds(options.IntervalSeconds), stoppingToken);
        // }
    }
}
