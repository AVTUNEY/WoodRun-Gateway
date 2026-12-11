using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers;

public interface ILlmDriver
{
    string Provider { get; }

    bool StreamingHasTokenCounts { get; }

    bool StreamTokenCountsAreTotals { get; }

    bool SupportsSystemRole(string? modelName);

    LlmIdentityResult CreateIdentity(LlmConfig config);

    LlmResult<LlmProviderRequest> ToFormat(JsonObject request, LlmModelConfig model, string routeType);

    LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType);

    LlmResult<string> FromFormat(string response, LlmModelConfig model, string routeType, IReadOnlySet<string> executedFilters) =>
        FromFormat(response, model, routeType);

    LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType);

    LlmStreamFrame FromStreamEvent(SseEvent streamEvent, LlmModelConfig model, string routeType, LlmStreamState streamState) =>
        FromStreamEvent(streamEvent, model, routeType);

    string? PreRequest(LlmRequestContext context, JsonObject request);

    ValueTask<string?> ConfigureRequestAsync(LlmRequestContext context);

    void PostRequest(PluginContext context);

    ValueTask<LlmSubrequestResult> SubrequestAsync(LlmSubrequest request, CancellationToken cancellationToken);
}
