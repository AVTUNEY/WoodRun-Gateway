using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Llama2;
using WoodRun.Llm.Drivers.Mistral;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class MistralUpstreamTests
{
    [Theory(DisplayName = "ai-proxy: (unit) mistral default url is the mistral api")]
    [InlineData(LlmRouteTypes.Chat, "/v1/chat/completions")]
    [InlineData(LlmRouteTypes.Completions, "/")]
    public async Task Default_url_is_the_mistral_api(string routeType, string path)
    {
        var context = Request(LlmProviders.Mistral, routeType, null);

        Assert.Null(await new MistralDriver(TestDrivers.Services).ConfigureRequestAsync(context));

        Assert.Equal(path, context.Plugin.UpstreamUri);
        Assert.Equal("Bearer key", context.Plugin.Http.Request.Headers.Authorization.ToString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) llama2 needs an upstream url")]
    public async Task Llama2_needs_an_upstream_url()
    {
        var driver = new Llama2Driver(TestDrivers.Services);

        Assert.Equal("missing upstream_url", await driver.ConfigureRequestAsync(Request(LlmProviders.Llama2, LlmRouteTypes.Chat, null)));
        var context = Request(LlmProviders.Llama2, LlmRouteTypes.Chat, "http://local.test:8080//raw/llm/v1/chat");
        Assert.Null(await driver.ConfigureRequestAsync(context));
        Assert.Equal("/raw/llm/v1/chat", context.Plugin.UpstreamUri);
    }

    private static LlmRequestContext Request(string provider, string routeType, string? upstreamUrl)
    {
        var model = new LlmModelConfig { Provider = provider, Name = "model", Options = new LlmModelOptions { UpstreamUrl = upstreamUrl } };
        var config = new LlmConfig { RouteType = routeType, Model = model, Auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = "Bearer key" } };
        return new LlmRequestContext(AzureUpstreamTests.Plugin("/", ""), config, model);
    }
}
