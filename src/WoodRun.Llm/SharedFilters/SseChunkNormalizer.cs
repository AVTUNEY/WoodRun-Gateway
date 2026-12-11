using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;

namespace WoodRun.Llm.SharedFilters;

internal sealed class SseChunkNormalizer(AiFilterContext context, LlmConfig llm)
{
    private const string DataPrefix = "data: ";
    private const string EventSeparator = "\n\n";

    public JsonNode? FinishReason { get; private set; }

    public bool HasFinishReason { get; private set; }

    public string Normalize(List<SseEvent> events)
    {
        var state = context.State;
        var driver = context.Services.Drivers.Find(llm.Model.Provider);
        var bodyBuffer = state.SseBodyBuffer;
        if (llm.Logging.LogPayloads && bodyBuffer is null)
        {
            bodyBuffer = new StringBuilder();
            state.SetSseBodyBuffer(bodyBuffer, NormalizeSseChunkFilter.FilterName);
        }

        var frame = new StringBuilder();
        foreach (var streamEvent in events)
        {
            var formatted = driver?.FromStreamEvent(streamEvent, state.ModelInUse, llm.RouteType, state.StreamState) ?? default;
            Append(frame, formatted.Formatted);
            Collect(formatted.Formatted, bodyBuffer);
            RecordUsage(driver, formatted.Usage);
        }

        return frame.ToString();
    }

    private static void Append(StringBuilder frame, string? formatted)
    {
        if (formatted is null)
        {
            return;
        }

        frame.Append(DataPrefix).Append(formatted).Append(EventSeparator);
    }

    private void Collect(string? formatted, StringBuilder? bodyBuffer)
    {
        if (formatted is null || formatted == LlmStreamContentTypes.SseTerminator
            || ResponseUsage.TryParse(Encoding.UTF8.GetBytes(formatted), out _) is not JsonObject chunk)
        {
            return;
        }

        if (chunk["choices"] is JsonArray { Count: > 0 } choices)
        {
            var first = choices[0] as JsonObject;
            HasFinishReason = first?.ContainsKey("finish_reason") == true;
            FinishReason = first?["finish_reason"]?.DeepClone();
        }

        bodyBuffer?.Append(TokenText(chunk));
    }

    private void RecordUsage(Drivers.ILlmDriver? driver, LlmTokenUsage? usage)
    {
        if (!llm.Logging.LogStatistics || usage is null || driver is null)
        {
            return;
        }

        var metrics = context.State.Metrics;
        if (driver.StreamTokenCountsAreTotals)
        {
            metrics.Set(AiMetric.PromptTokens, usage.PromptTokens ?? 0);
            metrics.Set(AiMetric.CompletionTokens, usage.CompletionTokens ?? 0);
            return;
        }

        metrics.Add(AiMetric.PromptTokens, usage.PromptTokens ?? 0);
        metrics.Add(AiMetric.CompletionTokens, usage.CompletionTokens ?? 0);
    }

    private static string TokenText(JsonObject chunk)
    {
        var first = chunk["choices"] is JsonArray { Count: > 0 } choices ? choices[0] as JsonObject : null;
        var delta = first?["delta"] as JsonObject;
        var token = delta is not null && delta.ContainsKey("content") ? delta["content"]
            : first is not null && first.ContainsKey("text") ? first["text"]
            : null;
        return LuaJson.AsString(token) ?? "";
    }
}
