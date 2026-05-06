namespace Messeges.Moderation.Contracts;

public sealed class ModerationItemResult
{
    public required string Text { get; init; }

    public int Toxicity { get; init; }

    public int Rudeness { get; init; }

    public required string Result { get; init; }

    public string? Error { get; init; }
}
