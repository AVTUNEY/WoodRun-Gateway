using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Snapshots;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Anthropic;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class AnthropicUpstreamTests
{
    private static readonly AnthropicDriver _anthropic = new(TestDrivers.Services);

    [Theory(DisplayName = "anthropic: default upstream is the messages or complete API")]
    [InlineData(LlmRouteTypes.Chat, "/v1/messages")]
    [InlineData(LlmRouteTypes.Completions, "/v1/complete")]
    public async Task Configures_the_anthropic_api(string routeType, string path)
    {
        var context = Request(LlmProviders.Anthropic, routeType, new LlmModelOptions { AnthropicVersion = "2023-06-01" });

        Assert.Null(await _anthropic.ConfigureRequestAsync(context));

        Assert.Equal(path, context.Plugin.UpstreamUri);
        Assert.Equal("2023-06-01", context.Plugin.Http.Request.Headers["anthropic-version"].ToString());
        Assert.Equal("anthropic-key", context.Plugin.Http.Request.Headers["x-api-key"].ToString());
    }

    [Fact(DisplayName = "anthropic: preserve mode keeps the client path on an upstream url")]
    public async Task Preserves_the_client_path()
    {
        var context = Request(LlmProviders.Anthropic, LlmRouteTypes.Preserve, new LlmModelOptions { AnthropicVersion = "2023-06-01", UpstreamUrl = "http://local.test:8080/ignored" }, "/v1/messages/count_tokens");

        Assert.Null(await _anthropic.ConfigureRequestAsync(context));

        Assert.Equal("/v1/messages/count_tokens", context.Plugin.UpstreamUri);
    }

    [Fact(DisplayName = "anthropic: rejects a foreign model")]
    public async Task Rejects_a_foreign_model() =>
        Assert.Equal("invalid model parameter", await _anthropic.ConfigureRequestAsync(Request(LlmProviders.Cohere, LlmRouteTypes.Chat, new LlmModelOptions())));

    [Fact(DisplayName = "anthropic: counts stream tokens and keeps the system role")]
    public void Declares_capabilities()
    {
        Assert.True(_anthropic.StreamingHasTokenCounts);
        Assert.False(_anthropic.StreamTokenCountsAreTotals);
        Assert.True(_anthropic.SupportsSystemRole("claude-2.1"));
    }

    private static LlmRequestContext Request(string provider, string routeType, LlmModelOptions options, string path = "/")
    {
        var model = new LlmModelConfig { Provider = provider, Name = "model", Options = options };
        var auth = new LlmAuthConfig { HeaderName = "x-api-key", HeaderValue = "anthropic-key" };
        var config = new LlmConfig { RouteType = routeType, Model = model, Auth = auth };
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Features.Get<IHttpRequestFeature>()!.RawTarget = path;
        return new LlmRequestContext(new PluginContext(http, ConfigSnapshot.Empty, "request", null), config, model);
    }
}
