using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Adapters;

public interface ILlmFormatAdapter
{
    string FormatId { get; }

    bool IsCompatible(string provider);

    JsonObject ToOpenAiRequest(JsonObject nativeRequest, PluginContext context);

    LlmResult<LlmTokenUsage> ExtractMetadata(string responseBody);

    string? ExtractResponseModel(string responseBody);
}
