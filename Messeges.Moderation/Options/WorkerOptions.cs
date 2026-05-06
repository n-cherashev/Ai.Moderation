namespace Messeges.Moderation.Options;

public sealed class WorkerOptions
{
    public const string SectionName = "Worker";

    public bool Enabled { get; set; }

    public int IntervalSeconds { get; set; } = 60;

    public List<string> SampleMessages { get; set; } = [];
}
