using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Gemini;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class GeminiUpstreamTests
{
    [Fact(DisplayName = "gemini: public API mode calls generateContent with the API key header")]
    public async Task Configures_the_public_api()
    {
        var auth = new LlmAuthConfig { HeaderName = "x-goog-api-key", HeaderValue = "123" };
        var context = Request(new LlmModelOptions(), auth, stream: false);

        TestDrivers.Gemini.PreRequest(context, []);
        Assert.Null(await TestDrivers.Gemini.ConfigureRequestAsync(context));

        Assert.Equal("/v1beta/models/gemini-1.5-pro:generateContent", context.Plugin.UpstreamUri);
        Assert.Equal("123", CloudDriverRequests.Header(context.Plugin, "x-goog-api-key"));
        Assert.Equal("identity", CloudDriverRequests.Header(context.Plugin, "Accept-Encoding"));
    }

    [Fact(DisplayName = "gemini: Vertex AI mode streams from the regional endpoint with the key in the query")]
    public async Task Configures_vertex_ai()
    {
        var vertex = new LlmGeminiOptions { ApiEndpoint = "us-central1-aiplatform.googleapis.com", ProjectId = "fake-project", LocationId = "us-central1" };
        var auth = new LlmAuthConfig { ParamName = "key", ParamValue = "secret", ParamLocation = "query" };
        var context = Request(new LlmModelOptions { Gemini = vertex }, auth, stream: true);

        Assert.Null(await TestDrivers.Gemini.ConfigureRequestAsync(context));

        Assert.Equal("/v1/projects/fake-project/locations/us-central1/publishers/google/models/gemini-1.5-pro:streamGenerateContent", context.Plugin.UpstreamUri);
        Assert.Equal("key=secret", context.Plugin.Request.RawQuery);
    }

    [Fact(DisplayName = "gemini: upstream_path overrides the path of upstream_url")]
    public async Task Applies_upstream_path_to_upstream_url()
    {
        var context = Request(new LlmModelOptions { UpstreamUrl = "http://127.0.0.1:9000/a/b", UpstreamPath = "//custom" }, null, stream: false);

        Assert.Null(await TestDrivers.Gemini.ConfigureRequestAsync(context));

        Assert.Equal("/custom", context.Plugin.UpstreamUri);
    }

    [Fact(DisplayName = "gemini: a service account identity sends a cached OAuth2 bearer token")]
    public async Task Sends_service_account_tokens()
    {
        await using var endpoint = await GeminiTokenEndpoint.StartAsync();
        var auth = new LlmAuthConfig { GcpUseServiceAccount = true, GcpServiceAccountJson = GeminiServiceAccounts.Json(endpoint.Url) };
        var identity = TestDrivers.Gemini.CreateIdentity(new LlmConfig { Auth = auth, Model = Model(new LlmModelOptions()) });

        foreach (var _ in Enumerable.Range(0, 2))
        {
            var context = Request(new LlmModelOptions(), auth, stream: false, identity.Identity);
            Assert.Null(await TestDrivers.Gemini.ConfigureRequestAsync(context));
            Assert.Equal("Bearer token-1", CloudDriverRequests.Header(context.Plugin, "Authorization"));
        }

        Assert.Single(endpoint.Forms);
    }

    [Fact(DisplayName = "gemini: service account JSON comes from the config or GCP_SERVICE_ACCOUNT")]
    public void Creates_identities()
    {
        var withEnvironment = new GeminiDriver(TestDrivers.Services, name => name == GeminiDriver.ServiceAccountVariable ? GeminiServiceAccounts.Json("http://x/token") : null);
        var useAccount = new LlmConfig { Auth = new LlmAuthConfig { GcpUseServiceAccount = true }, Model = Model(new LlmModelOptions()) };

        Assert.IsType<GeminiIdentity>(withEnvironment.CreateIdentity(useAccount).Identity);
        Assert.Equal("cloud-authentication with GCP failed", TestDrivers.Gemini.CreateIdentity(useAccount).Error);
        Assert.Equal(LlmIdentityResult.None, TestDrivers.Gemini.CreateIdentity(new LlmConfig { Model = Model(new LlmModelOptions()) }));
    }

    [Fact(DisplayName = "gemini: requests for another provider's model are refused")]
    public async Task Refuses_foreign_models()
    {
        var context = new LlmRequestContext(CloudDriverRequests.Plugin(), new LlmConfig(), new LlmModelConfig { Provider = LlmProviders.OpenAi });

        Assert.Equal("invalid model parameter", await new GeminiDriver(new LlmDriverServices(TestDrivers.Services.Http, TimeProvider.System, NullLoggerFactory.Instance)).ConfigureRequestAsync(context));
    }

    private static LlmModelConfig Model(LlmModelOptions options) => new() { Provider = LlmProviders.Gemini, Name = "gemini-1.5-pro", Options = options };

    private static LlmRequestContext Request(LlmModelOptions options, LlmAuthConfig? auth, bool stream, ILlmIdentity? identity = null)
    {
        var model = Model(options);
        return new LlmRequestContext(CloudDriverRequests.Plugin(), new LlmConfig { Model = model, Auth = auth }, model) { StreamMode = stream, Identity = identity };
    }
}
