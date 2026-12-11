using System.Text.Json.Nodes;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaAccessFixture : IAsyncLifetime
{
    private AwsLambdaHarness? _harness;

    internal AwsLambdaForwardProxy ForwardProxy { get; } = new();

    internal AwsLambdaHarness Harness => _harness ?? throw new InvalidOperationException("not started");

    internal HttpClient Proxy => Harness.Proxy;

    public async ValueTask InitializeAsync() =>
        _harness = await AwsLambdaHarness.StartAsync(port => AwsLambdaAccessRoutes.Config(port, ForwardProxy.Port));

    public async ValueTask DisposeAsync()
    {
        if (_harness is not null)
        {
            await _harness.DisposeAsync();
        }

        await ForwardProxy.DisposeAsync();
    }

    internal Task<ServerlessResponse> GetAsync(string host, string path = "/get?key1=some_value1&key2=some_value2&key3=some_value3") =>
        ServerlessRequests.GetAsync(Proxy, host, path);

    internal Task<ServerlessResponse> PostAsync(string host, string path, string body, string contentType, params (string Name, string Value)[] headers) =>
        ServerlessRequests.SendAsync(Proxy, HttpMethod.Post, host, path, body, contentType, headers);

    internal Task<ServerlessResponse> PostJsonAsync(string host, JsonNode body) =>
        PostAsync(host, "/post", body.ToJsonString(), "application/json");
}
