using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Anthropic;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class AnthropicFormatTests
{
    private static readonly AnthropicDriver _driver = new(TestDrivers.Services);

    public static TheoryData<string> Formats => [LlmRouteTypes.Chat, LlmRouteTypes.Completions];

    [Theory(DisplayName = "ai-proxy: (unit) anthropic format test converts to provider request format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_to_the_provider_request(string routeType)
    {
        var request = Fixtures.Json($"unit/requests/{FileName(routeType)}.json");

        var converted = _driver.ToFormat(request, Model(), routeType);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json($"unit/expected-requests/anthropic/{FileName(routeType)}.json"), converted.Value.Body);
    }

    [Theory(DisplayName = "ai-proxy: (unit) anthropic format test converts from provider response format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_from_the_provider_response(string routeType)
    {
        var response = Fixtures.Text($"unit/real-responses/anthropic/{FileName(routeType)}.json");

        var converted = _driver.FromFormat(response, Model(), routeType);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json($"unit/expected-responses/anthropic/{FileName(routeType)}.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Fact(DisplayName = "anthropic: chat request translates tools, tool calls and tool results")]
    public void Translates_function_calling_requests()
    {
        var request = JsonNode.Parse("""
            {"messages":[{"role":"user","content":"weather?"},
              {"role":"assistant","tool_calls":[{"id":"call_1","type":"function","function":{"name":"get_weather","arguments":"{\"city\":\"Paris\"}"}}]},
              {"role":"tool","tool_call_id":"call_1","content":"sunny"}],
             "tools":[{"type":"function","function":{"name":"get_weather","description":"d","parameters":{"type":"object"}}},{"type":"other"}],
             "tool_choice":"required","stream":true}
            """)!.AsObject();

        var converted = _driver.ToFormat(request, Model(), LlmRouteTypes.Chat);

        JsonAssert.Same("""
            {"messages":[{"role":"user","content":"weather?"},
              {"role":"assistant","content":[{"type":"tool_use","id":"call_1","name":"get_weather","input":{"city":"Paris"}}]},
              {"role":"user","content":[{"type":"tool_result","tool_use_id":"call_1","content":"sunny"}]}],
             "tools":[{"name":"get_weather","description":"d","input_schema":{"type":"object"}}],
             "tool_choice":{"type":"any"},"temperature":0.5,"max_tokens":512,"model":"claude-2.1","stream":true}
            """, converted.Value!.Body.ToJsonString());
    }

    [Theory(DisplayName = "anthropic: tool_choice conversion")]
    [InlineData("\"auto\"", """{"type":"auto"}""")]
    [InlineData("\"none\"", """{"type":"none"}""")]
    [InlineData("\"required\"", """{"type":"any"}""")]
    [InlineData("""{"type":"function","function":{"name":"my_function"}}""", """{"type":"tool","name":"my_function"}""")]
    [InlineData("\"sometimes\"", null)]
    [InlineData("""{"type":"other"}""", null)]
    [InlineData("12", null)]
    public void Converts_tool_choice(string choice, string? expected)
    {
        var request = JsonNode.Parse($$"""{"messages":[{"role":"user","content":"hi"}],"tool_choice":{{choice}}}""")!.AsObject();

        var body = _driver.ToFormat(request, Model(), LlmRouteTypes.Chat).Value!.Body;

        Assert.Equal(expected is null, !body.ContainsKey("tool_choice"));
        if (expected is not null)
        {
            JsonAssert.Same(JsonNode.Parse(expected), body["tool_choice"]);
        }
    }

    [Fact(DisplayName = "anthropic: a malformed request fails the transformation")]
    public void Reports_transformation_errors()
    {
        var badTools = JsonNode.Parse("""{"messages":[{"role":"user","content":"hi"}],"tools":"nope"}""")!.AsObject();
        var noPrompt = JsonNode.Parse("""{"other":true}""")!.AsObject();

        Assert.Equal("error transforming to anthropic://llm/v1/chat", _driver.ToFormat(badTools, Model(), LlmRouteTypes.Chat).Error);
        Assert.Equal("error transforming to anthropic://llm/v1/completions", _driver.ToFormat(noPrompt, Model(), LlmRouteTypes.Completions).Error);
        Assert.Equal("no transformer for anthropic://llm/v1/embeddings", _driver.ToFormat(noPrompt, Model(), "llm/v1/embeddings").Error);
    }

    [Fact(DisplayName = "anthropic: completions flatten chat messages into a Claude prompt")]
    public void Flattens_messages_into_a_prompt()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"system","content":"Be nice."},{"role":"user","content":"Hi"},{"role":"assistant","content":"Hello"}]}""")!.AsObject();

        var body = _driver.ToFormat(request, Model(), LlmRouteTypes.Completions).Value!.Body;

        Assert.Equal("Be nice.\n\nHuman: Hi\n\nAssistant: Hello\n\nAssistant:", body["prompt"]!.GetValue<string>());
        Assert.Equal(512, body["max_tokens_to_sample"]!.GetValue<double>());
    }

    [Fact(DisplayName = "anthropic: preserve mode passes the request through")]
    public void Preserves_the_request()
    {
        var request = JsonNode.Parse("""{"anything":"goes","max_tokens":1}""")!.AsObject();

        var converted = _driver.ToFormat(request, Model(), LlmRouteTypes.Preserve);

        Assert.Same(request, converted.Value!.Body);
        Assert.Null(converted.Value.ContentType);
        Assert.Equal(1, request["max_tokens"]!.GetValue<int>());
    }

    [Fact(DisplayName = "anthropic: response tool_use blocks become OpenAI tool calls")]
    public void Converts_tool_use_responses()
    {
        var response = """
            {"content":[{"type":"tool_use","id":"toolu_1","name":"get_weather","input":{"city":"Paris"}},{"type":"text","text":"Checking."}],
             "model":"claude-3","stop_reason":"tool_use","usage":{"input_tokens":10,"output_tokens":5}}
            """;

        var converted = JsonNode.Parse(_driver.FromFormat(response, Model(), LlmRouteTypes.Chat).Value!)!;

        JsonAssert.Same("""
            {"choices":[{"index":0,"finish_reason":"tool_calls","message":{"role":"assistant","content":"\nChecking.",
              "tool_calls":[{"id":"toolu_1","type":"function","function":{"name":"get_weather","arguments":"{\"city\":\"Paris\"}"}}]}}],
             "usage":{"prompt_tokens":10,"completion_tokens":5,"total_tokens":15},"model":"claude-3","object":"chat.completion"}
            """, converted.ToJsonString());
    }

    [Theory(DisplayName = "anthropic: response usage")]
    [InlineData("""{"content":[{"text":"a"}]}""", "\"no usage data returned from upstream\"")]
    [InlineData("""{"content":[{"text":"a"}],"usage":{"foo":0,"bar":0}}""", "{}")]
    [InlineData("""{"content":[{"text":"a"},{"text":"b"}],"usage":{"input_tokens":2}}""", """{"prompt_tokens":2}""")]
    public void Converts_usage(string response, string usage)
    {
        var converted = JsonNode.Parse(_driver.FromFormat(response, Model(), LlmRouteTypes.Chat).Value!)!;

        JsonAssert.Same(JsonNode.Parse(usage), converted["usage"]);
    }

    [Fact(DisplayName = "anthropic: response errors")]
    public void Reports_response_errors()
    {
        Assert.Equal("transformation failed from type anthropic://llm/v1/chat: 'content' not in anthropic://llm/v1/chat response", _driver.FromFormat("""{"error":{}}""", Model(), LlmRouteTypes.Chat).Error);
        Assert.Equal("transformation failed from type anthropic://llm/v1/completions: 'completion' not in anthropic://llm/v1/chat response", _driver.FromFormat("""{"error":{}}""", Model(), LlmRouteTypes.Completions).Error);
        Assert.Equal("transformation failed from type anthropic://llm/v1/chat: failed to decode anthropic response", _driver.FromFormat("<html>", Model(), LlmRouteTypes.Chat).Error);
        Assert.Equal("no transformer available from format anthropic://preserve", _driver.FromFormat("{}", Model(), LlmRouteTypes.Preserve).Error);
    }

    internal static LlmModelConfig Model() => new()
    {
        Name = "claude-2.1",
        Provider = LlmProviders.Anthropic,
        Options = new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, TopP = 1.0, AnthropicVersion = "2023-06-01" },
    };

    private static string FileName(string routeType) => routeType.Replace('/', '-');
}
