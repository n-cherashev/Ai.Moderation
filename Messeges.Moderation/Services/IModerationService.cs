using Messeges.Moderation.Contracts;

namespace Messeges.Moderation.Services;

public interface IModerationService
{
    Task<IReadOnlyList<ModerationItemResult>> AnalyzeAsync(
        IReadOnlyList<string> messages,
        string? model,
        CancellationToken cancellationToken);
}
