using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Llm.Client;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Azure;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class AzureManagedIdentityTests : IAsyncLifetime
{
    private readonly AzureClock _clock = new();
    private readonly LlmHttp _http = new();
    private AzureTokenServer? _server;

    public async ValueTask InitializeAsync() => _server = await AzureTokenServer.StartAsync();

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        if (_server is not null)
        {
            await _server.DisposeAsync();
        }
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure managed identity is off unless enabled")]
    public void Identity_is_off_by_default()
    {
        var identity = Driver().CreateIdentity(Config(new LlmAuthConfig { HeaderName = "api-key", HeaderValue = "azure-key" }));

        Assert.Null(identity.Identity);
        Assert.Null(identity.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure managed identity reads missing ids from the environment")]
    public void Identity_reads_the_environment()
    {
        var environment = new Dictionary<string, string> { ["AZURE_CLIENT_ID"] = "env-client", ["AZURE_TENANT_ID"] = "env-tenant" };

        var identity = Driver(environment).CreateIdentity(Config(new LlmAuthConfig { AzureUseManagedIdentity = true, AzureClientSecret = "secret" }));

        Assert.Equal(new AzureCredentials("env-client", "secret", "env-tenant"), ((AzureManagedIdentity)identity.Identity!).Credentials);
    }

    [Fact(DisplayName = "ai-proxy: (access) azure managed identity sends an instance metadata token and caches it")]
    public async Task Sends_and_caches_an_instance_metadata_token()
    {
        var driver = Driver();
        var identity = driver.CreateIdentity(Config(new LlmAuthConfig { AzureUseManagedIdentity = true, AzureClientId = "user-assigned" })).Identity;

        var first = await ConfigureAsync(driver, identity);
        var second = await ConfigureAsync(driver, identity);

        Assert.Equal("Bearer imds-token", first.Http.Request.Headers.Authorization.ToString());
        Assert.Equal("Bearer imds-token", second.Http.Request.Headers.Authorization.ToString());
        var request = Assert.Single(_server!.Requests);
        Assert.Equal("GET", request.Method);
        Assert.Equal("true", request.Metadata);
        Assert.Equal("?api-version=2018-02-01&resource=https%3A%2F%2Fcognitiveservices.azure.com&client_id=user-assigned", request.Query);
    }

    [Fact(DisplayName = "ai-proxy: (access) azure managed identity refreshes a token before it expires")]
    public async Task Refreshes_an_expiring_token()
    {
        var driver = Driver();
        var identity = driver.CreateIdentity(Config(new LlmAuthConfig { AzureUseManagedIdentity = true })).Identity;

        await ConfigureAsync(driver, identity);
        _clock.Advance(TimeSpan.FromMinutes(56));
        await ConfigureAsync(driver, identity);

        Assert.Equal(2, _server!.Requests.Count);
    }

    [Fact(DisplayName = "ai-proxy: (access) azure managed identity uses the client secret flow when a tenant and secret are set")]
    public async Task Uses_the_client_secret_flow()
    {
        var driver = Driver();
        var auth = new LlmAuthConfig { AzureUseManagedIdentity = true, AzureClientId = "client-1", AzureClientSecret = "s3cret/+", AzureTenantId = "tenant-1" };
        var identity = driver.CreateIdentity(Config(auth)).Identity;

        var plugin = await ConfigureAsync(driver, identity);

        Assert.Equal("Bearer secret-token", plugin.Http.Request.Headers.Authorization.ToString());
        var request = Assert.Single(_server!.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("grant_type=client_credentials&client_id=client-1&client_secret=s3cret%2F%2B&scope=https%3A%2F%2Fcognitiveservices.azure.com%2F.default", request.Body);
    }

    [Fact(DisplayName = "ai-proxy: (access) azure managed identity failure answers 500")]
    public async Task Fails_when_no_token_is_issued()
    {
        var driver = Driver();
        var auth = new LlmAuthConfig { AzureUseManagedIdentity = true, AzureClientId = "client-1", AzureClientSecret = "secret", AzureTenantId = "unknown" };
        var identity = driver.CreateIdentity(Config(auth)).Identity;

        var plugin = await ConfigureAsync(driver, identity);

        Assert.Equal(ResponseSource.Exit, plugin.Response.Source);
        Assert.Equal(string.Empty, plugin.Http.Request.Headers.Authorization.ToString());
    }

    private AzureDriver Driver(Dictionary<string, string>? environment = null)
    {
        var services = new LlmDriverServices(_http, _clock, NullLoggerFactory.Instance);
        var options = new AzureIdentityOptions
        {
            AuthorityHost = _server!.BaseUrl,
            InstanceMetadataUrl = _server.BaseUrl + "/metadata/identity/oauth2/token",
            ReadEnvironment = name => environment?.GetValueOrDefault(name),
        };
        return new AzureDriver(services, options);
    }

    private static async Task<PluginContext> ConfigureAsync(AzureDriver driver, ILlmIdentity? identity)
    {
        var config = Config(null);
        var plugin = AzureUpstreamTests.Plugin("/", "");
        var context = new LlmRequestContext(plugin, config, config.Model) { Identity = identity };

        Assert.Null(await driver.ConfigureRequestAsync(context));
        return plugin;
    }

    private static LlmConfig Config(LlmAuthConfig? auth) => new()
    {
        RouteType = LlmRouteTypes.Chat,
        Auth = auth,
        Model = new LlmModelConfig { Provider = LlmProviders.Azure, Name = "gpt-4", Options = AzureUpstreamTests.Options() },
    };
}
