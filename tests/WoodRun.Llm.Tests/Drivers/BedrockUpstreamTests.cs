using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Bedrock;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;
using WoodRun.Pdk.Aws;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class BedrockUpstreamTests
{
    private static readonly DateTimeOffset _now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly byte[] _body = Encoding.UTF8.GetBytes("""{"messages":[]}""");

    [Fact(DisplayName = "bedrock: converse-stream requests are signed with SigV4 for the bedrock service")]
    public async Task Signs_converse_requests()
    {
        var driver = Driver(new Dictionary<string, string> { ["AWS_REGION"] = "us-east-1" });
        var config = Config(new LlmModelOptions(), new LlmAuthConfig { AwsAccessKeyId = "AKID", AwsSecretAccessKey = "secret" });
        var context = Request(config, driver.CreateIdentity(config).Identity, stream: true);

        driver.PreRequest(context, []);
        Assert.Null(await driver.ConfigureRequestAsync(context));

        var path = "/model/anthropic.claude-3-sonnet:0/converse-stream";
        Assert.Equal(path, context.Plugin.UpstreamUri);
        Assert.Equal("gzip, identity", CloudDriverRequests.Header(context.Plugin, "Accept-Encoding"));
        Assert.Equal("20300101T120000Z", CloudDriverRequests.Header(context.Plugin, "X-Amz-Date"));
        var expected = AwsSignatureV4.Sign(new AwsSigningRequest("POST", path, [], [new("Host", "bedrock-runtime.us-east-1.amazonaws.com")], _body, "us-east-1", "bedrock"), new AwsCredentials("AKID", "secret", null, DateTimeOffset.MaxValue), _now);
        Assert.Equal(expected.Authorization, CloudDriverRequests.Header(context.Plugin, "Authorization"));
        Assert.StartsWith("AWS4-HMAC-SHA256 Credential=AKID/20300101/us-east-1/bedrock/aws4_request, SignedHeaders=host;x-amz-date, ", expected.Authorization, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "bedrock: environment keys sign upstream_url requests without the session token")]
    public async Task Signs_with_environment_keys_without_session_token()
    {
        var driver = Driver(new Dictionary<string, string> { ["AWS_ACCESS_KEY_ID"] = "ENV", ["AWS_SECRET_ACCESS_KEY"] = "env-secret", ["AWS_SESSION_TOKEN"] = "ignored" });
        var config = Config(new LlmModelOptions { UpstreamUrl = "http://127.0.0.1:8181/bedrock/chat", Bedrock = new LlmBedrockOptions { AwsRegion = "eu-west-1" } }, null);
        var context = Request(config, driver.CreateIdentity(config).Identity, stream: false);

        Assert.Null(await driver.ConfigureRequestAsync(context));

        Assert.Equal("/bedrock/chat", context.Plugin.UpstreamUri);
        Assert.Contains("Credential=ENV/20300101/eu-west-1/bedrock/aws4_request", CloudDriverRequests.Header(context.Plugin, "Authorization"), StringComparison.Ordinal);
        Assert.Equal("", CloudDriverRequests.Header(context.Plugin, "X-Amz-Security-Token"));
    }

    [Fact(DisplayName = "bedrock: the identity needs a region from the config or AWS_REGION")]
    public void Requires_a_region()
    {
        var driver = Driver(new Dictionary<string, string>());

        Assert.Equal("AWS region not specified anywhere", driver.CreateIdentity(Config(new LlmModelOptions(), null)).Error);
        Assert.Equal("ap-south-1", ((BedrockIdentity)driver.CreateIdentity(Config(new LlmModelOptions { Bedrock = new LlmBedrockOptions { AwsRegion = "ap-south-1" } }, null)).Identity!).Region);
        Assert.Equal("eu-north-1", ((BedrockIdentity)Driver(new Dictionary<string, string> { ["AWS_DEFAULT_REGION"] = "eu-north-1" }).CreateIdentity(Config(new LlmModelOptions(), null)).Identity!).Region);
    }

    [Fact(DisplayName = "bedrock: a missing identity or a foreign model fails the request configuration")]
    public async Task Fails_without_identity()
    {
        var driver = Driver(new Dictionary<string, string>());
        var config = Config(new LlmModelOptions(), null);

        Assert.NotNull(await driver.ConfigureRequestAsync(Request(config, null, stream: false)));
        Assert.Equal("invalid model parameter", await driver.ConfigureRequestAsync(new LlmRequestContext(CloudDriverRequests.Plugin(), config, new LlmModelConfig { Provider = LlmProviders.Gemini })));
    }

    private static BedrockDriver Driver(IReadOnlyDictionary<string, string> variables) =>
        new(new LlmDriverServices(TestDrivers.Services.Http, new CloudManualTime(_now), NullLoggerFactory.Instance), new AwsEnvironment(name => variables.GetValueOrDefault(name), static _ => null));

    private static LlmConfig Config(LlmModelOptions options, LlmAuthConfig? auth) =>
        new() { Auth = auth, Model = new LlmModelConfig { Provider = LlmProviders.Bedrock, Name = "anthropic.claude-3-sonnet:0", Options = options } };

    private static LlmRequestContext Request(LlmConfig config, ILlmIdentity? identity, bool stream) =>
        new(CloudDriverRequests.Plugin(), config, config.Model) { StreamMode = stream, Identity = identity, UpstreamBody = _body };
}
