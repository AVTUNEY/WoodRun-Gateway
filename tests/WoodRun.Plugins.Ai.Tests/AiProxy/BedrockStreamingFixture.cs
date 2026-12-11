using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class BedrockStreamingFixture : IAsyncLifetime
{
    private FakeBedrock? _upstream;
    private AiGateway? _gateway;

    internal FakeBedrock Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeBedrock.StartAsync();
        var url = _upstream.Url(FakeBedrock.FunctionsPath);
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(
            AiConfig.Route("/bedrock/llm/v1/chat/functions/good", AiConfig.AiProxy(Plugin(url, ""))),
            AiConfig.Route("/bedrock-native/llm/v1/chat/functions/good", AiConfig.AiProxy(Plugin(url, ",\"llm_format\":\"bedrock\"")))));
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }
    }

    private static string Plugin(string url, string extra) => AiConfig.Plugin(
        "llm/v1/chat",
        """{"allow_override":false,"aws_access_key_id":"mock-key","aws_secret_access_key":"mock-secret"}""",
        $$$$"""{"name":"aws-titan-v1:0","provider":"bedrock","options":{"max_tokens":512,"temperature":0.6,"upstream_url":"{{{{url}}}}","input_cost":20.0,"output_cost":20.0,"bedrock":{"aws_region":"us-east-1"}}}""",
        """{"log_payloads":false,"log_statistics":true}""",
        extra);
}
