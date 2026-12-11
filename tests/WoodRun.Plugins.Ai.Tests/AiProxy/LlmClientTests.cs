using System.Text;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Llm;
using WoodRun.Llm.Client;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class LlmClientTests(OpenAiFixture fixture) : IClassFixture<OpenAiFixture>
{
    private static readonly LlmServices _services = new(PluginServices.Default);

    [Fact(DisplayName = "llm: ai_introspect_body returns the first choice and records analytics")]
    public async Task Introspects_a_body()
    {
        var context = Context();

        var result = await Client("/llm/v1/chat/good").IntrospectBodyAsync(context, "What is 1 + 1?", "You are a calculator.");

        Assert.Null(result.Error);
        Assert.Equal("The sum of 1 + 1 is 2.", result.Value);
        var sent = fixture.Upstream.Last("/llm/v1/chat/good")!.Json!;
        Assert.Equal("system", sent["messages"]![0]!["role"]!.GetValue<string>());
        Assert.Equal("gpt-3.5-turbo", sent["model"]!.GetValue<string>());
        var keys = context.SerializeEdits.Select(static edit => edit.Key).ToList();
        Assert.Equal(["ai.test-plugin.payload.request", "ai.test-plugin.payload.response", "ai.test-plugin.meta", "ai.test-plugin.usage", "ai.test-plugin.cache"], keys);
        var usage = context.SerializeEdits.Single(static edit => edit.Key == "ai.test-plugin.usage").Value!;
        Assert.Equal(37, usage["total_tokens"]!.GetValue<double>());
        Assert.Equal(0.00037, usage["cost"]!.GetValue<double>(), 10);
    }

    [Fact(DisplayName = "llm: ai_introspect_body extracts a regular expression match")]
    public async Task Extracts_a_match()
    {
        var client = Client("/llm/v1/chat/good");

        var matched = await client.IntrospectBodyAsync(Context(), "q", "p", LlmClient.ResponsePattern("\\d\\.$"));
        var unmatched = await client.IntrospectBodyAsync(Context(), "q", "p", LlmClient.ResponsePattern("^xyz"));

        Assert.Equal("2.", matched.Value);
        Assert.Equal("AI response did not match specified regular expression", unmatched.Error);
    }

    [Fact(DisplayName = "llm: ai_introspect_body reports a failing AI service")]
    public async Task Reports_failures()
    {
        var result = await Client("/llm/v1/chat/nowhere").IntrospectBodyAsync(Context(), "q", "p");

        Assert.Equal("failed to introspect request with AI service: status code 404", result.Error);
    }

    [Theory(DisplayName = "llm: parse_json_instructions")]
    [InlineData("""{"headers":{"a":"b"},"body":"text","status":201}""", "\"text\"", "201")]
    [InlineData("""{"just":"a body"}""", """{"just":"a body"}""", "200")]
    public void Parses_json_instructions(string input, string body, string status)
    {
        var parsed = LlmClient.ParseJsonInstructions(input);

        Assert.Null(parsed.Error);
        Assert.Equal(body, parsed.Value!.Body!.ToJsonString());
        Assert.Equal(status, parsed.Value.Status.ToJsonString());
        Assert.Equal("input not table or string", LlmClient.ParseJsonInstructions("12").Error);
    }

    private LlmClient Client(string path)
    {
        var config = new LlmConfig
        {
            RouteType = LlmRouteTypes.Chat,
            Auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = "Bearer openai-key" },
            Model = new LlmModelConfig
            {
                Name = "gpt-3.5-turbo",
                Provider = LlmProviders.OpenAi,
                Options = new LlmModelOptions { UpstreamUrl = fixture.Upstream.Url(path), InputCost = 10, OutputCost = 10 },
            },
            Logging = new LlmLoggingConfig { LogPayloads = true, LogStatistics = true },
        };
        return LlmClient.Create(config, _services, new LlmClientOptions("test-plugin", "plugin-id")).Value!;
    }

    private static PluginContext Context()
    {
        var http = new DefaultHttpContext();
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("""{"original":true}"""));
        return new PluginContext(http, ConfigSnapshot.Empty, "request", null);
    }
}
