using WoodRun.Llm.Filters;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

internal sealed class AiPromptDecoratorCtxChecker : IPluginHandler, IHeaderFilterPhase
{
    public const string Header = "ctx-checker-last-ai-namespaced-ctx";

    public void HeaderFilter(PluginContext context)
    {
        if (context.Shared.TryGetValue(AiRequestState.SharedKey, out var value) && value is AiRequestState state)
        {
            var dump = string.Concat(state.RequestBodySource, " ", state.RequestBody?.ToJsonString());
            context.Response.SetHeader(Header, Uri.EscapeDataString(dump));
        }
    }
}
