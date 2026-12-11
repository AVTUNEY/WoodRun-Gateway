using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AzureFunctions;

public sealed class AzureFunctionsAccessFixture : IAsyncLifetime
{
    private const int AzureHttpPort = 80;

    private ServerlessKestrel? _azure;
    private ServerlessGateway? _gateway;

    internal HttpClient Proxy => (_gateway ?? throw new InvalidOperationException("not started")).Proxy;

    public async ValueTask InitializeAsync()
    {
        _azure = await AzureFunctionsFakeHost.StartAsync();
        var dns = new ServerlessFakeDns().Map("azure.example.test", IPAddress.Loopback).RewritePort(AzureHttpPort, _azure.Port);
        _gateway = await ServerlessGateway.StartAsync(Config(), dns.Network());
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_azure is not null)
        {
            await _azure.DisposeAsync();
        }
    }

    internal static JsonObject Plugin(string? extra = null)
    {
        var config = new JsonObject
        {
            ["https"] = false,
            ["appname"] = "azure",
            ["hostdomain"] = "example.test",
            ["routeprefix"] = "request",
            ["functionname"] = "test-func-name",
            ["apikey"] = "anything_but_an_API_key",
            ["clientid"] = "and_no_clientid",
        };
        foreach (var (name, value) in extra is null ? [] : JsonNode.Parse(extra)!.AsObject())
        {
            config[name] = value?.DeepClone();
        }

        return config;
    }

    private static string Config()
    {
        var config = JsonNode.Parse(AwsLambda.AwsLambdaDeclarative.Config(
            "azure-functions",
            ("azure2.test", Plugin()),
            ("azure-nokey.test", Plugin("""{"apikey":null,"clientid":null}""")),
            ("azure-unknown.test", Plugin("""{"hostdomain":"unknown.test"}"""))))!.AsObject();
        config["services"] = new JsonArray(new JsonObject
        {
            ["name"] = "azure3",
            ["host"] = "azure.example.test",
            ["port"] = 80,
            ["path"] = "/request",
            ["routes"] = new JsonArray(new JsonObject
            {
                ["name"] = "azure3-route",
                ["hosts"] = new JsonArray("azure3.test"),
                ["plugins"] = new JsonArray(new JsonObject { ["name"] = "azure-functions", ["config"] = Plugin() }),
            }),
        });
        return config.ToJsonString();
    }
}
