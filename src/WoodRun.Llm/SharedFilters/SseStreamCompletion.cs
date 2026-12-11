using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.SharedFilters;

internal static class SseStreamCompletion
{
    private const double CharactersPerToken = 4;
    private static readonly char[] _luaSpaces = [' ', '\t', '\n', '\v', '\f', '\r'];

    public static void Complete(AiFilterContext context, LlmConfig llm, JsonNode? finishReason, bool hasFinishReason)
    {
        var state = context.State;
        var metrics = state.Metrics;
        var response = state.SseBodyBuffer?.ToString();
        var prompt = metrics.Get(AiMetric.PromptTokens);
        var completion = metrics.Get(AiMetric.CompletionTokens);
        if (llm.Logging.LogStatistics && completion == 0)
        {
            completion = Math.Ceiling(Encoding.UTF8.GetByteCount((response ?? "").Trim(_luaSpaces)) / CharactersPerToken);
            metrics.Set(AiMetric.CompletionTokens, completion);
        }

        metrics.Set(AiMetric.UsageCost, LlmCost.Compute(prompt, completion, llm.Model.Options));
        var composite = Composite(response, finishReason, hasFinishReason, llm.Logging.LogPayloads);
        composite["usage"] = new JsonObject
        {
            ["prompt_tokens"] = prompt,
            ["completion_tokens"] = completion,
            ["total_tokens"] = metrics.Get(AiMetric.TotalTokens),
        };
        state.SetResponseBody(Encoding.UTF8.GetBytes(CjsonText.Encode(composite)), NormalizeSseChunkFilter.FilterName);
        state.SseBodyBuffer?.Clear();
    }

    private static JsonObject Composite(string? response, JsonNode? finishReason, bool hasFinishReason, bool logPayloads)
    {
        var choice = new JsonObject();
        if (hasFinishReason)
        {
            choice["finish_reason"] = finishReason;
        }

        choice["index"] = 0;
        choice["logprobs"] = null;
        var message = new JsonObject { ["role"] = "assistant" };
        if (response is not null)
        {
            message["content"] = response;
        }

        choice["message"] = message;
        var composite = new JsonObject { ["choices"] = new JsonArray(choice), ["object"] = "chat.completion" };
        if (!logPayloads)
        {
            composite["response"] = false;
        }
        else if (response is not null)
        {
            composite["response"] = response;
        }

        return composite;
    }
}
