using System.Text.Json.Nodes;
using WoodRun.Llm.Client;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiRequestTransformer;

public sealed class AiRequestTransformerUnitTests(FakeOpenAiFixture fixture) : IClassFixture<FakeOpenAiFixture>
{
    private const string PluginName = "ai-request-transformer";
    private const string SystemPrompt = "You are a mathematician. Multiply all numbers in my JSON request, by 2. Return me the JSON output only";

    [Theory(DisplayName = "ai-request-transformer: (unit) transformer tests, exact json response, transforms request based on LLM instructions")]
    [InlineData("openai", "gpt-4", "")]
    [InlineData("cohere", "command", "")]
    [InlineData("anthropic", "claude-2.1", "")]
    [InlineData("azure", "gpt-4", "")]
    [InlineData("llama2", "llama2", ",\"llama2_format\":\"raw\"")]
    [InlineData("mistral", "mistral", ",\"mistral_format\":\"ollama\"")]
    public async Task Transforms_with_exact_json(string provider, string model, string options)
    {
        var client = AiTransformerClients.Create(Format(provider, model, "/chat/" + provider, options), PluginName);

        var result = await client.IntrospectBodyAsync(AiTransformerClients.Context(), AiTransformerConfigs.RequestBody, SystemPrompt);

        Assert.Null(result.Error);
        AiJson.Same(JsonNode.Parse(AiTransformerConfigs.ExpectedFlat), JsonNode.Parse(result.Value!));
    }

    [Fact(DisplayName = "ai-request-transformer: (unit) openai transformer tests, pattern matchers, transforms request based on LLM instructions, with json extraction pattern")]
    public async Task Extracts_json_with_a_pattern()
    {
        var client = AiTransformerClients.Create(Format("openai", "gpt-4", "/not-json", ""), PluginName);

        var result = await client.IntrospectBodyAsync(AiTransformerClients.Context(), AiTransformerConfigs.RequestBody, SystemPrompt, LlmClient.ResponsePattern("\\{((.|\n)*)\\}"));

        Assert.Null(result.Error);
        AiJson.Same(JsonNode.Parse(AiTransformerConfigs.ExpectedFlat), JsonNode.Parse(result.Value!));
    }

    [Fact(DisplayName = "ai-request-transformer: (unit) openai transformer tests, pattern matchers, transforms request based on LLM instructions, but fails to match pattern")]
    public async Task Fails_to_match_a_pattern()
    {
        var client = AiTransformerClients.Create(Format("openai", "gpt-4", "/not-json", ""), PluginName);

        var result = await client.IntrospectBodyAsync(AiTransformerClients.Context(), AiTransformerConfigs.RequestBody, SystemPrompt, LlmClient.ResponsePattern("\\#*\\="));

        Assert.Null(result.Value);
        Assert.Equal("AI response did not match specified regular expression", result.Error);
    }

    private string Format(string provider, string model, string path, string options) => string.Concat(
        $$"""{"route_type":"llm/v1/chat","logging":{"log_payloads":false,"log_statistics":false},"model":{"name":"{{model}}","provider":"{{provider}}","options":{"max_tokens":512,"temperature":0.5,"upstream_url":"{{fixture.Upstream.Url(path)}}"{{options}}""",
        $$$"""}},"auth":{"header_name":"Authorization","header_value":"Bearer {{{provider}}}-key"}}""");
}
