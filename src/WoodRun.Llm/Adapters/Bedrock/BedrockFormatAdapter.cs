using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Llm.Adapters.Bedrock;

public sealed partial class BedrockFormatAdapter : ILlmFormatAdapter
{
    private const string StreamOperation = "converse-stream";

    public string FormatId => LlmProviders.Bedrock;

    public bool IsCompatible(string provider) => provider == LlmProviders.Bedrock;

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

        var usage = LuaTables.Get(decoded.Value, "usage") as JsonObject;
        return LlmResults.Ok(new LlmTokenUsage(LuaJson.AsNumber(usage?["inputTokens"]) ?? 0, LuaJson.AsNumber(usage?["outputTokens"]) ?? 0));
    }

    public string? ExtractResponseModel(string responseBody) => null;

    internal static JsonObject ToOpenAiRequest(JsonObject nativeRequest, string path, IReadOnlyDictionary<string, string>? captures)
    {
        ArgumentNullException.ThrowIfNull(nativeRequest);
        var coordinates = NativeModelPath.From(captures, ParsePath, path);
        var request = new JsonObject
        {
            ["model"] = UriDecoding.Unescape(coordinates.Model ?? ""),
            ["stream"] = coordinates.Operation == StreamOperation,
        };
        if (nativeRequest["messages"] is JsonArray { Count: > 0 } messages)
        {
            request["messages"] = BedrockNativeMessages.Extract(messages, nativeRequest["system"]);
        }

        AddParameters(request, nativeRequest["inferenceConfig"]);
        if (LuaTables.Get(nativeRequest["toolConfig"], "tools") is JsonArray { Count: > 0 } tools)
        {
            request["tools"] = Tools(tools);
        }

        return request;
    }

    private static void AddParameters(JsonObject request, JsonNode? inferenceConfig)
    {
        if (!LuaTables.IsTable(inferenceConfig))
        {
            return;
        }

        LuaTables.Copy(request, "temperature", inferenceConfig, "temperature");
        LuaTables.Copy(request, "max_tokens", inferenceConfig, "maxTokens");
        LuaTables.Copy(request, "top_p", inferenceConfig, "topP");
        LuaTables.Copy(request, "stop", inferenceConfig, "stopSequences");
    }

    private static JsonArray Tools(JsonArray tools)
    {
        var converted = new JsonArray();
        foreach (var tool in tools)
        {
            if (!LuaTables.IsTruthy(tool, "toolSpec"))
            {
                continue;
            }

            var spec = LuaTables.Get(tool, "toolSpec");
            var function = new JsonObject();
            LuaTables.Copy(function, "name", spec, "name");
            LuaTables.Copy(function, "description", spec, "description");
            if (LuaTables.IsTruthy(spec, "inputSchema"))
            {
                LuaTables.CopyTruthy(function, "parameters", LuaTables.Get(spec, "inputSchema"), "json");
            }

            converted.Add((JsonNode)new JsonObject { ["type"] = "function", ["function"] = function });
        }

        return converted;
    }

    private static (string? Model, string? Operation) ParsePath(string path)
    {
        var match = ModelPath().Match(path);
        return match.Success ? (match.Groups[1].Value, match.Groups[2].Value) : (null, null);
    }

    [GeneratedRegex(@"/model/([^/]+)/([^/]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModelPath();
}
