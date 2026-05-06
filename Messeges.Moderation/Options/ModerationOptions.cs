namespace Messeges.Moderation.Options;

public sealed class ModerationOptions
{
    public const string SectionName = "Moderation";

    public int MaxBatchSize { get; set; } = 50;

    public int ToxicityThreshold { get; set; } = 70;

    public int RudenessThreshold { get; set; } = 65;
}
