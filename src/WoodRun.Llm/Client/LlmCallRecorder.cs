using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Client;

internal sealed class LlmCallRecorder(LlmConfig config, string pluginName, string pluginId, TimeProvider time)
{
    private const double MillisecondsPerSecond = 1000;

    public async ValueTask BeforeAsync(PluginContext context, AiRequestState state, JsonObject request)
    {
        Drivers.LlmAuthInjection.ApplyBody(request, config.Auth);
        if (config.Logging.LogPayloads)
        {
            var raw = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
            context.SetSerializeValue(LlmLogKeys.Key(pluginName, LlmLogKeys.Payload, LlmLogKeys.Request), Encoding.UTF8.GetString(raw));
        }

        Container(state).RequestStart = time.GetTimestamp();
    }

    public LlmResult<bool> After(PluginContext context, AiRequestState state, string response)
    {
        if (ResponseParsing.Parse(response) is not JsonObject parsed)
        {
            return LlmResults.Fail<bool>("failed to decode LLM response from JSON");
        }

        var analytics = Container(state);
        analytics.Meta[LlmLogKeys.PluginId] = pluginId;
        analytics.Meta[LlmLogKeys.ProviderName] = config.Model.Provider;
        analytics.Meta[LlmLogKeys.RequestModel] = state.ModelInUse.Name ?? LlmProviders.Unspecified;
        analytics.Meta[LlmLogKeys.ResponseModel] = parsed["model"]?.DeepClone() ?? config.Model.Name;
        RecordLatency(analytics, parsed["usage"] as JsonObject);
        foreach (var (key, value) in state.ExtraMeta ?? [])
        {
            analytics.Meta[key] = value?.DeepClone();
        }

        RecordUsage(state, analytics, parsed);
        analytics.Payload = new JsonObject { [LlmLogKeys.Response] = response };
        Serialize(context, analytics, response);
        return LlmResults.Ok(true);
    }

    private LlmCallAnalytics Container(AiRequestState state)
    {
        if (!state.CallAnalytics.TryGetValue(pluginName, out var analytics))
        {
            analytics = new LlmCallAnalytics();
            state.CallAnalytics[pluginName] = analytics;
        }

        return analytics;
    }

    private void RecordLatency(LlmCallAnalytics analytics, JsonObject? usage)
    {
        if (analytics.RequestStart is not { } start)
        {
            return;
        }

        var latency = Math.Floor(time.GetElapsedTime(start).TotalSeconds * MillisecondsPerSecond);
        analytics.Meta[LlmLogKeys.LlmLatency] = latency;
        if (LuaJson.AsNumber(usage?["completion_tokens"]) is { } completion)
        {
            analytics.Usage[LlmLogKeys.TimePerToken] = completion > 0 ? Math.Floor(latency / completion) : 0;
        }
    }

    private void RecordUsage(AiRequestState state, LlmCallAnalytics analytics, JsonObject response)
    {
        if (response["usage"] is not JsonObject usage)
        {
            var estimate = LlmTokenEstimator.CalculateCost(response, 1.0);
            state.Metrics.Set(AiMetric.CompletionTokens, estimate.IsSuccess ? estimate.Value : 0);
            return;
        }

        var prompt = LuaJson.AsNumber(usage["prompt_tokens"]);
        var completion = LuaJson.AsNumber(usage["completion_tokens"]);
        CopyWhenPresent(analytics.Usage, LlmLogKeys.PromptTokens, prompt);
        CopyWhenPresent(analytics.Usage, LlmLogKeys.CompletionTokens, completion);
        CopyWhenPresent(analytics.Usage, LlmLogKeys.TotalTokens, LuaJson.AsNumber(usage["total_tokens"]));
        state.Metrics.Set(AiMetric.PromptTokens, prompt);
        state.Metrics.Set(AiMetric.CompletionTokens, completion);
        if (prompt is { } promptTokens && completion is { } completionTokens && config.Model.Options is { InputCost: not null, OutputCost: not null } options)
        {
            var cost = LlmCost.Compute(promptTokens, completionTokens, options);
            analytics.Usage[LlmLogKeys.Cost] = cost;
            state.Metrics.Set(AiMetric.UsageCost, cost);
        }
    }

    private void Serialize(PluginContext context, LlmCallAnalytics analytics, string response)
    {
        if (config.Logging.LogPayloads)
        {
            context.SetSerializeValue(LlmLogKeys.Key(pluginName, LlmLogKeys.Payload, LlmLogKeys.Response), response);
        }

        if (config.Logging.LogStatistics)
        {
            context.SetSerializeValue(LlmLogKeys.Key(pluginName, LlmLogKeys.Meta), analytics.Meta.DeepClone());
            context.SetSerializeValue(LlmLogKeys.Key(pluginName, LlmLogKeys.Usage), analytics.Usage.DeepClone());
            context.SetSerializeValue(LlmLogKeys.Key(pluginName, LlmLogKeys.Cache), analytics.Cache.DeepClone());
        }
    }

    private static void CopyWhenPresent(JsonObject target, string key, double? value)
    {
        if (value is { } present)
        {
            target[key] = present;
        }
    }
}
