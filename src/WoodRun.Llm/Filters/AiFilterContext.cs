using WoodRun.Llm.Drivers;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Filters;

public sealed class AiFilterContext(PluginContext plugin, AiPluginConfig config, AiRequestState state, LlmServices services)
{
    public PluginContext Plugin { get; } = plugin;

    public AiPluginConfig Config { get; } = config;

    public AiRequestState State { get; } = state;

    public LlmServices Services { get; } = services;

    public LlmIdentityResult Identity { get; init; } = LlmIdentityResult.None;

    public AiBodyChunk? Chunk { get; init; }
}
