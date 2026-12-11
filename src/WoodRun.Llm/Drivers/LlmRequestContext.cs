using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Drivers;

public sealed class LlmRequestContext(PluginContext plugin, LlmConfig config, LlmModelConfig model)
{
    public PluginContext Plugin { get; } = plugin;

    public LlmConfig Config { get; } = config;

    public LlmModelConfig Model { get; } = model;

    public bool StreamMode { get; init; }

    public string? LlmFormat { get; init; }

    public ILlmIdentity? Identity { get; init; }

    public ReadOnlyMemory<byte> UpstreamBody { get; init; }
}
