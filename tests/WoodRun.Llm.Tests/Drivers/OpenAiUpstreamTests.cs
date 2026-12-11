using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Snapshots;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class OpenAiUpstreamTests
{
    [Theory]
    [InlineData(LlmRouteTypes.Chat, "/v1/chat/completions")]
    [InlineData(LlmRouteTypes.Completions, "/v1/completions")]
    public void Default_url_is_the_openai_api(string routeType, string path)
    {
        var context = Request(routeType, new LlmModelOptions());

        var url = LlmUpstreamTarget.Resolve(context, LlmUpstreamUrls.Format(LlmProviders.OpenAi)!, LlmUpstreamUrls.Operation(LlmProviders.OpenAi, routeType)?.Path);

        Assert.Equal(new LlmUrl("https", "api.openai.com", 443, path), url);
    }

    [Fact]
    public void Upstream_path_replaces_the_operation_path_and_upstream_url_wins()
    {
        var withPath = Request(LlmRouteTypes.Chat, new LlmModelOptions { UpstreamPath = "/custom" });
        var withUrl = Request(LlmRouteTypes.Chat, new LlmModelOptions { UpstreamUrl = "http://local.test/v1/x?ignored=1", UpstreamPath = "/custom" });

        Assert.Equal("/custom", LlmUpstreamTarget.Resolve(withPath, "https://api.openai.com:443", "/v1/chat/completions").Path);
        Assert.Equal(new LlmUrl("http", "local.test", null, "/v1/x"), LlmUpstreamTarget.Resolve(withUrl, "https://api.openai.com:443", "/v1/chat/completions"));
    }

    [Fact]
    public void Preserve_mode_sends_the_client_path_unless_an_upstream_path_is_set()
    {
        var preserve = Request(LlmRouteTypes.Preserve, new LlmModelOptions(), "/client/path");
        var withPath = Request(LlmRouteTypes.Preserve, new LlmModelOptions { UpstreamPath = "/fixed" }, "/client/path");
        var url = new LlmUrl("https", "api.openai.com", 443, "/v1/chat/completions");

        Assert.Equal("/client/path", LlmUpstreamTarget.OverrideForPreserve(preserve, url).Path);
        Assert.Equal("/v1/chat/completions", LlmUpstreamTarget.OverrideForPreserve(withPath, url).Path);
    }

    [Fact]
    public async Task Configure_request_sets_path_auth_header_and_query()
    {
        var auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = "Bearer key", ParamName = "apikey", ParamValue = "secret", ParamLocation = "query" };
        var context = Request(LlmRouteTypes.Chat, new LlmModelOptions { UpstreamUrl = "http://local.test:8080//v1/chat" }, "/", auth, "?b=2&a=1");

        Assert.Null(await TestDrivers.OpenAi.ConfigureRequestAsync(context));

        Assert.Equal("/v1/chat", context.Plugin.UpstreamUri);
        Assert.Equal("Bearer key", context.Plugin.Http.Request.Headers.Authorization.ToString());
        Assert.Equal("a=1&apikey=secret&b=2", context.Plugin.Request.RawQuery);
    }

    [Fact]
    public async Task Configure_request_rejects_a_foreign_model()
    {
        var context = new LlmRequestContext(Plugin("/", ""), new LlmConfig(), new LlmModelConfig { Provider = LlmProviders.Cohere });

        Assert.Equal("invalid model parameter", await TestDrivers.OpenAi.ConfigureRequestAsync(context));
    }

    private static LlmRequestContext Request(string routeType, LlmModelOptions options, string path = "/", LlmAuthConfig? auth = null, string query = "")
    {
        var model = new LlmModelConfig { Provider = LlmProviders.OpenAi, Name = "gpt-4", Options = options };
        var config = new LlmConfig { RouteType = routeType, Model = model, Auth = auth };
        return new LlmRequestContext(Plugin(path, query), config, model);
    }

    private static PluginContext Plugin(string path, string query)
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Features.Get<IHttpRequestFeature>()!.RawTarget = path + query;
        return new PluginContext(http, ConfigSnapshot.Empty, "request", null);
    }
}
