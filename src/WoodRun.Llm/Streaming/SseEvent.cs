namespace WoodRun.Llm.Streaming;

public sealed record SseEvent(string? Event = null, string? Id = null, string? Data = null);
