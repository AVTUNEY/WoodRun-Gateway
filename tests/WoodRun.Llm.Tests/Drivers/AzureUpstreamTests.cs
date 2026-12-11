using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Snapshots;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Azure;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class AzureUpstreamTests
{
    private static readonly AzureDriver _driver = new(TestDrivers.Services);

    [Theory(DisplayName = "ai-proxy: (unit) azure default url is built from instance and deployment")]
    [InlineData(LlmRouteTypes.Chat, "/openai/deployments/gpt-3.5-custom/chat/completions")]
    [InlineData(LlmRouteTypes.Completions, "/openai/deployments/gpt-3.5-custom/completions")]
    public void Default_url_uses_instance_and_deployment(string routeType, string path)
    {
        var context = Request(routeType, Options());

        Assert.Equal(new LlmUrl("https", "001-woodrun-t.openai.azure.com", 443, path), AzureUpstream.Resolve(context));
    }

    [Fact(DisplayName = "ai-proxy: (access) azure preserve override path from path params")]
    public async Task Preserve_appends_the_upstream_path_to_the_deployment()
    {
        var options = Options() with { AzureDeploymentId = "azure-other-instance", UpstreamPath = "/other/operation" };
        var context = Request(LlmRouteTypes.Preserve, options, "/ai/openai/deployments/azure-other-instance/other/operation");

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Equal(new LlmUrl("https", "001-woodrun-t.openai.azure.com", 443, "/openai/deployments/azure-other-instance/other/operation"), AzureUpstream.Resolve(context));
        Assert.Equal("/openai/deployments/azure-other-instance/other/operation", context.Plugin.UpstreamUri);
    }

    [Fact(DisplayName = "ai-proxy: (access) azure preserve without upstream_path sends the client path")]
    public async Task Preserve_sends_the_client_path()
    {
        var context = Request(LlmRouteTypes.Preserve, Options(), "/override/path/completely");

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Equal("/override/path/completely", context.Plugin.UpstreamUri);
    }

    [Theory(DisplayName = "ai-proxy: (unit) azure sends the client api-version or the configured one")]
    [InlineData("", "api-version=2023-05-15")]
    [InlineData("?api-version=2024-01-01&b=1", "api-version=2024-01-01&b=1")]
    [InlineData("?api-version=one&api-version=two", "api-version=one")]
    public async Task Sends_an_api_version(string query, string expected)
    {
        var context = Request(LlmRouteTypes.Chat, Options(), "/", query);

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Equal(expected, context.Plugin.Request.RawQuery);
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure adds header and query auth")]
    public async Task Adds_header_and_query_auth()
    {
        var auth = new LlmAuthConfig { HeaderName = "api-key", HeaderValue = "azure-key", ParamName = "key", ParamValue = "secret", ParamLocation = "query" };
        var context = Request(LlmRouteTypes.Chat, Options(), "/", "", auth);

        Assert.Null(await _driver.ConfigureRequestAsync(context));

        Assert.Equal("azure-key", context.Plugin.Http.Request.Headers["api-key"].ToString());
        Assert.Equal("api-version=2023-05-15&key=secret", context.Plugin.Request.RawQuery);
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure records instance, deployment and api version for statistics")]
    public void Records_extra_metadata()
    {
        var context = Request(LlmRouteTypes.Chat, Options(), logStatistics: true);

        Assert.Null(_driver.PreRequest(context, []));

        var meta = AiRequestState.For(context.Plugin, TimeProvider.System).ExtraMeta;
        JsonAssert.Same("""{"azure_instance_id":"001-woodrun-t","azure_deployment_id":"gpt-3.5-custom","azure_api_version":"2023-05-15"}""", meta!.ToJsonString());
        Assert.Equal("gzip, identity", context.Plugin.Http.Request.Headers.AcceptEncoding.ToString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure rejects a foreign model")]
    public async Task Rejects_a_foreign_model()
    {
        var context = new LlmRequestContext(Plugin("/", ""), new LlmConfig(), new LlmModelConfig { Provider = LlmProviders.OpenAi });

        Assert.Equal("invalid model parameter", _driver.PreRequest(context, []));
        Assert.Equal("invalid model parameter", await _driver.ConfigureRequestAsync(context));
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure one-shot url carries the api version")]
    public void Subrequest_url_carries_the_api_version()
    {
        var config = new LlmConfig { RouteType = LlmRouteTypes.Chat, Model = new LlmModelConfig { Provider = LlmProviders.Azure, Options = Options() } };

        Assert.Equal("https://001-woodrun-t.openai.azure.com:443/openai/deployments/gpt-3.5-custom/chat/completions?api-version=2023-05-15", AzureUpstream.SubrequestUrl(config));
    }

    internal static LlmModelOptions Options() => new()
    {
        AzureInstance = "001-woodrun-t",
        AzureDeploymentId = "gpt-3.5-custom",
        AzureApiVersion = "2023-05-15",
    };

    private static LlmRequestContext Request(string routeType, LlmModelOptions options, string path = "/", string query = "", LlmAuthConfig? auth = null, bool logStatistics = false)
    {
        var model = new LlmModelConfig { Provider = LlmProviders.Azure, Name = "gpt-3.5-turbo", Options = options };
        var config = new LlmConfig { RouteType = routeType, Model = model, Auth = auth, Logging = new LlmLoggingConfig { LogStatistics = logStatistics } };
        return new LlmRequestContext(Plugin(path, query), config, model);
    }

    internal static PluginContext Plugin(string path, string query)
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Features.Get<IHttpRequestFeature>()!.RawTarget = path + query;
        return new PluginContext(http, ConfigSnapshot.Empty, "request", null);
    }
}
