using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Requests;

public static class LlmConfigDefaults
{
    public static JsonObject Merge(JsonObject request, LlmModelOptions? options)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (options is null)
        {
            return request;
        }

        SetWhenPresent(request, "temperature", options.Temperature);
        SetWhenPresent(request, "max_tokens", options.MaxTokens);
        SetWhenPresent(request, "top_p", options.TopP);
        SetWhenPresent(request, "top_k", options.TopK);
        return request;
    }

    private static void SetWhenPresent(JsonObject request, string key, double? value)
    {
        if (value is { } present)
        {
            request[key] = present;
        }
    }
}
