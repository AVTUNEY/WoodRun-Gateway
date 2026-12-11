using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Snapshots;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Cohere;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class CohereUpstreamTests
{
    private static readonly CohereDriver _cohere = new(TestDrivers.Services);

    [Theory(DisplayName = "cohere: default upstream is the chat or generate API")]
    [InlineData(LlmRouteTypes.Chat, "/v1/chat")]
    [InlineData(LlmRouteTypes.Completions, "/v1/generate")]
    public async Task Configures_the_cohere_api(string routeType, string path)
    {
        var context = Request(LlmProviders.Cohere, routeType, new LlmModelOptions());

        Assert.Null(await _cohere.ConfigureRequestAsync(context));

        Assert.Equal(path, context.Plugin.UpstreamUri);
        Assert.Equal("cohere-key", context.Plugin.Http.Request.Headers.Authorization.ToString());
    }

    [Fact(DisplayName = "cohere: rejects a foreign model")]
    public async Task Rejects_a_foreign_model() =>
        Assert.Equal("invalid model parameter", await _cohere.ConfigureRequestAsync(Request(LlmProviders.Anthropic, LlmRouteTypes.Chat, new LlmModelOptions())));

    [Fact(DisplayName = "cohere: counts stream tokens and keeps the system role")]
    public void Declares_capabilities()
    {
        Assert.True(_cohere.StreamingHasTokenCounts);
        Assert.False(_cohere.StreamTokenCountsAreTotals);
        Assert.True(_cohere.SupportsSystemRole("command"));
    }

    private static LlmRequestContext Request(string provider, string routeType, LlmModelOptions options, string path = "/")
    {
        var model = new LlmModelConfig { Provider = provider, Name = "model", Options = options };
        var auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = "cohere-key" };
        var config = new LlmConfig { RouteType = routeType, Model = model, Auth = auth };
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Features.Get<IHttpRequestFeature>()!.RawTarget = path;
        return new LlmRequestContext(new PluginContext(http, ConfigSnapshot.Empty, "request", null), config, model);
    }
}
