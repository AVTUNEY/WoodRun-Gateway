using WoodRun.Llm.Drivers;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Llm.Filters;

public static class AiPlugins
{
    public static IPluginHandler CreateHandler(AiPipeline pipeline, AiPluginConfig config, LlmServices services)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(services);
        var runner = new AiPhaseRunner(pipeline, config, services, Identity(config, services));
        return pipeline.Has(AiStage.Streaming) ? new AiStreamingPluginHandler(runner) : new AiPluginHandler(runner);
    }

    private static LlmIdentityResult Identity(AiPluginConfig config, LlmServices services) =>
        config.Llm is { } llm && services.Drivers.Find(llm.Model.Provider) is { } driver
            ? driver.CreateIdentity(llm)
            : LlmIdentityResult.None;
}
