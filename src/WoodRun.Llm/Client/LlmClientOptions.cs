using WoodRun.Llm.Drivers;

namespace WoodRun.Llm.Client;

public sealed record LlmClientOptions(string PluginName, string PluginId)
{
    public LlmHttpOptions Http { get; init; } = LlmHttpOptions.Default;

    public ILlmIdentity? Identity { get; init; }
}
