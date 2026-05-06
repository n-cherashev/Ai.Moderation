namespace Messeges.Moderation.Contracts;

public sealed class ModerationRequest
{
    public required List<string> Messages { get; init; }

    public string? Model { get; init; }
}
