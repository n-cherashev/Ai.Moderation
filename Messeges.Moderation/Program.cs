using Messeges.Moderation.Contracts;
using Messeges.Moderation.Options;
using Messeges.Moderation.Services;
using Messeges.Moderation.Workers;
using Microsoft.Extensions.Options;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection(LlmOptions.SectionName));
builder.Services.Configure<ModerationOptions>(builder.Configuration.GetSection(ModerationOptions.SectionName));
builder.Services.Configure<WorkerOptions>(builder.Configuration.GetSection(WorkerOptions.SectionName));

var llmOptions = builder.Configuration.GetSection(LlmOptions.SectionName).Get<LlmOptions>() ?? new LlmOptions();
if (!llmOptions.Provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException($"Провайдер {llmOptions.Provider} пока не поддерживается в MVP.");

builder.Services.AddChatClient(new OllamaApiClient(new Uri(llmOptions.BaseUrl), llmOptions.Model));

builder.Services.AddScoped<IModerationService, ModerationService>();
builder.Services.AddHostedService<ModerationWorker>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/moderation/analyze", async (
    ModerationRequest request,
    IModerationService moderationService,
    IOptions<ModerationOptions> moderationOptions,
    CancellationToken cancellationToken) =>
{
    if (request.Messages.Count == 0)
        return Results.BadRequest(new { error = "Нужно передать минимум одно сообщение." });

    if (request.Messages.Count > moderationOptions.Value.MaxBatchSize)
    {
        return Results.BadRequest(new
        {
            error = $"Размер батча превышает лимит {moderationOptions.Value.MaxBatchSize}."
        });
    }

    var results = await moderationService.AnalyzeAsync(request.Messages, request.Model, cancellationToken);
    return Results.Ok(new ModerationResponse { Items = results });
});

app.Run();
