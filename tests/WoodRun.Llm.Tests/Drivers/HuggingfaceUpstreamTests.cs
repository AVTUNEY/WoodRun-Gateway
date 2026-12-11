using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Huggingface;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class HuggingfaceUpstreamTests
{
    private static readonly HuggingfaceDriver _driver = new(TestDrivers.Services);

    [Theory(DisplayName = "ai-proxy: (unit) huggingface endpoint for each route type")]
    [InlineData(LlmRouteTypes.Chat, null, "https://api-inference.huggingface.co/models/org/model/v1/chat/completions")]
    [InlineData(LlmRouteTypes.Completions, null, "https://api-inference.huggingface.co/models/org/model")]
    [InlineData(LlmRouteTypes.Chat, "http://local.test:8080", "http://local.test:8080/v1/chat/completions")]
    [InlineData(LlmRouteTypes.Completions, "http://local.test:8080", "http://local.test:8080")]
    public void Builds_the_endpoint(string routeType, string? upstreamUrl, string expected)
    {
        var model = new LlmModelConfig { Provider = LlmProviders.Huggingface, Name = "org/model", Options = new LlmModelOptions { UpstreamUrl = upstreamUrl } };

        Assert.Equal(expected, HuggingfaceEndpoint.Url(routeType, model));
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface keeps the route path when the endpoint has none")]
    public async Task Keeps_the_route_path_without_an_endpoint_path()
    {
        var context = Request(LlmRouteTypes.Completions, "org/model", "http://local.test:8080");

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Null(context.Plugin.UpstreamUri);
        Assert.Equal("Bearer huggingface-key", context.Plugin.Http.Request.Headers.Authorization.ToString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface always sends the configured auth header")]
    public async Task Always_overrides_the_client_auth_header()
    {
        var context = Request(LlmRouteTypes.Chat, "org/model", null);
        context.Plugin.Http.Request.Headers.Authorization = "Bearer client";

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Equal("/models/org/model/v1/chat/completions", context.Plugin.UpstreamUri);
        Assert.Equal("Bearer huggingface-key", context.Plugin.Http.Request.Headers.Authorization.ToString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface without model name nor upstream url answers 400")]
    public async Task Rejects_a_request_without_an_endpoint()
    {
        var context = Request(LlmRouteTypes.Chat, null, null);

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Equal(ResponseSource.Exit, context.Plugin.Response.Source);
    }

    private static LlmRequestContext Request(string routeType, string? name, string? upstreamUrl)
    {
        var model = new LlmModelConfig { Provider = LlmProviders.Huggingface, Name = name, Options = new LlmModelOptions { UpstreamUrl = upstreamUrl } };
        var config = new LlmConfig { RouteType = routeType, Model = model, Auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = "Bearer huggingface-key", AllowOverride = true } };
        return new LlmRequestContext(AzureUpstreamTests.Plugin("/", ""), config, model);
    }
}
