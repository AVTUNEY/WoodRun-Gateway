using System.Text.Json.Nodes;

namespace WoodRun.Llm.Analytics;

public sealed class LlmCallAnalytics
{
    public JsonObject Meta { get; } = [];

    public JsonObject Usage { get; } = [];

    public JsonObject Cache { get; } = [];

    public JsonObject? Payload { get; set; }

    public long? RequestStart { get; set; }
}
