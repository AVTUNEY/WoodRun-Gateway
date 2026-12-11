using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Adapters.Gemini;

public sealed partial class GeminiFormatAdapter : ILlmFormatAdapter
{
    private const string StreamOperation = "streamGenerateContent";

    public string FormatId => LlmProviders.Gemini;

    public bool IsCompatible(string provider) => provider == LlmProviders.Gemini;

    public JsonObject ToOpenAiRequest(JsonObject nativeRequest, PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return ToOpenAiRequest(nativeRequest, context.Request.Path, context.UriCaptures);
    }

    public LlmResult<LlmTokenUsage> ExtractMetadata(string responseBody)
    {
        var decoded = LuaTables.Decode(responseBody);
        if (!decoded.IsSuccess)
        {
            return LlmResults.Fail<LlmTokenUsage>(decoded.Error!);
        }

        var usage = LuaTables.Get(decoded.Value, "usageMetadata") as JsonObject;
        return LlmResults.Ok(new LlmTokenUsage(LuaJson.AsNumber(usage?["promptTokenCount"]) ?? 0, LuaJson.AsNumber(usage?["candidatesTokenCount"]) ?? 0));
    }

    public string? ExtractResponseModel(string responseBody) =>
        LuaJson.AsString(LuaTables.Get(LuaTables.Decode(responseBody).Value, "modelVersion"));

    internal static JsonObject ToOpenAiRequest(JsonObject nativeRequest, string path, IReadOnlyDictionary<string, string>? captures)
    {
        ArgumentNullException.ThrowIfNull(nativeRequest);
        var coordinates = NativeModelPath.From(captures, ParsePath, path);
        var request = new JsonObject();
        if (coordinates.Model is { } model)
        {
            request["model"] = model;
        }

        request["stream"] = coordinates.Operation == StreamOperation;
        switch (nativeRequest["contents"])
        {
            case JsonArray { Count: > 0 } contents:
                request["messages"] = GeminiNativeMessages.Extract(contents, nativeRequest["system_instruction"]);
                break;
            case JsonObject { Count: > 0 } single:
                request["messages"] = new JsonArray(GeminiNativeMessages.ToOpenAi(single));
                break;
        }

        AddParameters(request, nativeRequest["generationConfig"]);
        if (nativeRequest["tools"] is JsonArray { Count: > 0 } tools && LuaTables.Get(tools[0], "function_declarations") is JsonArray { Count: > 0 } declarations)
        {
            request["tools"] = Tools(declarations);
        }

        return request;
    }

    private static void AddParameters(JsonObject request, JsonNode? generationConfig)
    {
        if (!LuaTables.IsTable(generationConfig))
        {
            return;
        }

        LuaTables.Copy(request, "temperature", generationConfig, "temperature");
        LuaTables.Copy(request, "max_tokens", generationConfig, "maxOutputTokens");
        LuaTables.Copy(request, "top_p", generationConfig, "topP");
        LuaTables.Copy(request, "top_k", generationConfig, "topK");
        LuaTables.Copy(request, "stop", generationConfig, "stopSequences");
    }

    private static JsonArray Tools(JsonArray declarations)
    {
        var tools = new JsonArray();
        foreach (var declaration in declarations)
        {
            tools.Add((JsonNode)new JsonObject { ["type"] = "function", ["function"] = declaration?.DeepClone() });
        }

        return tools;
    }

    private static (string? Model, string? Operation) ParsePath(string path)
    {
        var match = ModelPath().Match(path);
        return match.Success ? (match.Groups[1].Value, match.Groups[2].Value) : (null, null);
    }

    [GeneratedRegex(@"/models/([^:]+):([^/]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModelPath();
}
