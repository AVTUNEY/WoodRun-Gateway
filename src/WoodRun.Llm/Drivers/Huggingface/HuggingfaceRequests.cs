using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Huggingface;

internal static class HuggingfaceRequests
{
    private const string JsonContentType = "application/json";

    private static readonly string[] _sampling = ["top_k", "top_p", "temperature"];

    public static LlmProviderRequest? ToHuggingface(string routeType, JsonObject request, LlmModelConfig model)
    {
        if (DefaultParameters(request) is not { } parameters)
        {
            return null;
        }

        if (routeType == LlmRouteTypes.Completions)
        {
            MovePromptToInputs(request);
        }

        request["options"] = Options(model.Options?.Huggingface);
        request["parameters"] = parameters;
        if (model.Name is { } name)
        {
            request["model"] = name;
        }

        return new LlmProviderRequest(request, JsonContentType);
    }

    private static JsonObject? DefaultParameters(JsonObject request)
    {
        var existing = request["parameters"];
        if (LuaJson.IsTruthy(request, "parameters") && existing is not JsonObject)
        {
            return null;
        }

        var parameters = existing as JsonObject ?? [];
        request.Remove("parameters");
        foreach (var key in _sampling)
        {
            CopyWhenAbsent(parameters, key, request);
        }

        if (!parameters.ContainsKey("max_tokens"))
        {
            Assign(parameters, LuaJson.IsTruthy(request, "messages") ? "max_length" : "max_new_tokens", request, "max_tokens");
        }

        foreach (var key in _sampling)
        {
            request.Remove(key);
        }

        request.Remove("max_tokens");
        return parameters;
    }

    private static void CopyWhenAbsent(JsonObject parameters, string key, JsonObject request)
    {
        if (!parameters.ContainsKey(key))
        {
            Assign(parameters, key, request, key);
        }
    }

    private static void Assign(JsonObject target, string key, JsonObject source, string sourceKey)
    {
        if (source.TryGetPropertyValue(sourceKey, out var value))
        {
            target[key] = value?.DeepClone();
            return;
        }

        target.Remove(key);
    }

    private static void MovePromptToInputs(JsonObject request)
    {
        Assign(request, "inputs", request, "prompt");
        request.Remove("prompt");
    }

    private static JsonObject Options(LlmHuggingfaceOptions? options) => new()
    {
        ["use_cache"] = options?.UseCache ?? false,
        ["wait_for_model"] = options?.WaitForModel ?? false,
    };
}
