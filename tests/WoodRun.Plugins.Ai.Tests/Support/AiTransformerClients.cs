using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Llm;
using WoodRun.Llm.Client;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiTransformerClients
{
    public static LlmServices Services { get; } = new(PluginServices.Default);

    public static LlmClient Create(string llmJson, string pluginName)
    {
        var config = JsonNode.Parse(llmJson).Deserialize(LlmConfig.JsonTypeInfo)!;
        if (Services.Drivers.Find(config.Model.Provider) is null)
        {
            Assert.Skip(string.Concat("the ", config.Model.Provider, " driver is not ported yet (ADR-0015 step 7.2)"));
        }

        var created = LlmClient.Create(config, Services, new LlmClientOptions(pluginName, "plugin-id"));
        Assert.Null(created.Error);
        return created.Value!;
    }

    public static PluginContext Context()
    {
        var http = new DefaultHttpContext();
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(AiTransformerConfigs.RequestBody));
        return new PluginContext(http, ConfigSnapshot.Empty, "request", null);
    }
}
