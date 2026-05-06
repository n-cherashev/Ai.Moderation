namespace Messeges.Moderation.Options;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public string Provider { get; set; } = "Ollama";

    public string BaseUrl { get; set; } = "http://ollama:11434";

    public string Model { get; set; } = "qwen2.5:1.5b";

    public int TimeoutSeconds { get; set; } = 30;
}
