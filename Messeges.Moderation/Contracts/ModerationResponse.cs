namespace Messeges.Moderation.Contracts;

public sealed class ModerationResponse
{
    public required IReadOnlyList<ModerationItemResult> Items { get; init; }
}
