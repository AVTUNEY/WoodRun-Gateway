using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Bedrock;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class BedrockFormatTests
{
    [Fact(DisplayName = "ai-proxy: (unit) bedrock format test converts to provider request format correctly")]
    public void Converts_to_the_provider_request()
    {
        var request = Fixtures.Json("unit/requests/llm-v1-chat.json");

        var converted = TestDrivers.Bedrock.ToFormat(request, Model("bedrock"), LlmRouteTypes.Chat);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json("unit/expected-requests/bedrock/llm-v1-chat.json"), converted.Value.Body);
    }

    [Fact(DisplayName = "ai-proxy: (unit) bedrock format test converts from provider response format correctly")]
    public void Converts_from_the_provider_response()
    {
        var response = Fixtures.Text("unit/real-responses/bedrock/llm-v1-chat.json");

        var converted = TestDrivers.Bedrock.FromFormat(response, Model("bedrock"), LlmRouteTypes.Chat);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json("unit/expected-responses/bedrock/llm-v1-chat.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Fact(DisplayName = "ai-proxy: (unit) bedrock tools transforms openai tools to bedrock tools GOOD")]
    public void Transforms_openai_tools()
    {
        var tools = BedrockTools.ToBedrock(UnitSpecSamples.OpenAiTools["tools"]);

        JsonAssert.Same(
            """[{"toolSpec":{"description":"Check a product is in stock.","inputSchema":{"json":{"properties":{"product_name":{"type":"string"}},"required":["product_name"],"type":"object"}},"name":"check_stock"}}]""",
            tools!.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) bedrock tools transforms openai tools to bedrock tools NO_TOOLS and NIL")]
    public void Ignores_missing_tools()
    {
        Assert.Null(BedrockTools.ToBedrock(UnitSpecSamples.Chat));
        Assert.Null(BedrockTools.ToBedrock(null));
    }

    [Fact(DisplayName = "ai-proxy: (unit) bedrock tools transforms bedrock tools to openai tools GOOD")]
    public void Transforms_bedrock_tool_calls()
    {
        var content = (JsonArray)UnitSpecSamples.BedrockToolsResponse["output"]!["message"]!["content"]!;

        var tools = BedrockTools.FromBedrock(content);

        JsonAssert.Same("""{"name":"sumArea","arguments":"{\"areas\":[121,212,313]}"}""", tools![0]!["function"]!.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) bedrock tools transforms guardrails into bedrock generation config")]
    public void Passes_guardrails()
    {
        var converted = BedrockRequests.ToConverse(UnitSpecSamples.ChatWithGuardrails, new LlmModelConfig { Name = "some-model", Provider = LlmProviders.Bedrock });

        JsonAssert.Same("""{"guardrailIdentifier":"yu5xwvfp4sud","guardrailVersion":"1","trace":"enabled"}""", converted.Value!["guardrailConfig"]!.ToJsonString());
    }

    [Theory(DisplayName = "bedrock: system prompts are refused for models without system role support")]
    [InlineData("amazon.titan-text-express-v1")]
    [InlineData("cohere.command-light-text-v14")]
    [InlineData("mistral.mixtral-8x7b-instruct-v0:1")]
    public void Refuses_system_prompts(string model)
    {
        var converted = TestDrivers.Bedrock.ToFormat(UnitSpecSamples.Chat, Model(model), LlmRouteTypes.Chat);

        Assert.Equal($"error transforming to bedrock://llm/v1/chat: system prompts are unsupported for model '{model}", converted.Error);
        Assert.False(TestDrivers.Bedrock.SupportsSystemRole(model));
        Assert.True(TestDrivers.Bedrock.SupportsSystemRole("anthropic.claude-3-sonnet"));
    }

    [Fact(DisplayName = "bedrock: legacy bedrock.toolConfig and additionalModelRequestFields keep the reference array wrapping")]
    public void Wraps_legacy_fields()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"user","content":"hi"}],"bedrock":{"toolConfig":{"toolChoice":{"auto":{}}},"additionalModelRequestFields":{"top_k":5}}}""")!.AsObject();
        var withTools = request.DeepClone().AsObject();
        withTools["tools"] = UnitSpecSamples.OpenAiTools["tools"]!.DeepClone();

        var legacy = BedrockRequests.ToConverse(request, Model("anthropic.claude")).Value!;
        var mixed = BedrockRequests.ToConverse(withTools, Model("anthropic.claude")).Value!;

        JsonAssert.Same("""[{"toolChoice":{"auto":{}}}]""", legacy["toolConfig"]!.ToJsonString());
        JsonAssert.Same("""[{"top_k":5}]""", legacy["additionalModelRequestFields"]!.ToJsonString());
        JsonAssert.Same("""{"toolChoice":{"auto":{}}}""", mixed["toolConfig"]!["1"]!.ToJsonString());
        Assert.Equal("check_stock", mixed["toolConfig"]!["tools"]![0]!["toolSpec"]!["name"]!.GetValue<string>());
    }

    [Fact(DisplayName = "bedrock: tool results and assistant tool calls become Converse tool blocks")]
    public void Converts_tool_round_trips()
    {
        var request = JsonNode.Parse("""
            {"messages":[{"role":"user","content":"add"},
             {"role":"assistant","tool_calls":[{"id":"t1","type":"function","function":{"name":"add","arguments":"{\"a\":2}"}}]},
             {"role":"tool","tool_call_id":"t1","content":"14"}]}
            """)!.AsObject();

        var converted = BedrockRequests.ToConverse(request, Model("anthropic.claude")).Value!;

        JsonAssert.Same(
            """
            [{"role":"user","content":[{"text":"add"}]},
             {"role":"assistant","content":[{"toolUse":{"toolUseId":"t1","name":"add","input":{"a":2}}}]},
             {"role":"user","content":[{"toolResult":{"toolUseId":"t1","content":[{"json":{"result":14}}]}}]}]
            """,
            converted["messages"]!.ToJsonString());
        Assert.Equal("failed to decode function response arguments, not JSON format", BedrockRequests.ToConverse(Parse("""{"messages":[{"role":"tool","content":"not json"}]}"""), Model("x")).Error);
    }

    [Fact(DisplayName = "bedrock: responses are mapped with usage, stop reason and trace")]
    public void Converts_tool_responses()
    {
        var converted = TestDrivers.Bedrock.FromFormat(UnitSpecSamples.BedrockToolsResponse.ToJsonString(), Model("cohere.command-r"), LlmRouteTypes.Chat);

        var json = JsonNode.Parse(converted.Value!)!;
        Assert.Equal("tool_calls", json["choices"]![0]!["finish_reason"]!.GetValue<string>());
        JsonAssert.Same("""{"prompt_tokens":410,"completion_tokens":115,"total_tokens":525}""", json["usage"]!.ToJsonString());
        Assert.Equal("transformation failed from type bedrock://llm/v1/chat: no generation candidates received from Bedrock, or max_tokens too short", TestDrivers.Bedrock.FromFormat("{}", Model("x"), LlmRouteTypes.Chat).Error);
    }

    private static JsonObject Parse(string json) => JsonNode.Parse(json)!.AsObject();

    private static LlmModelConfig Model(string name) => new()
    {
        Name = name,
        Provider = LlmProviders.Bedrock,
        Options = new LlmModelOptions { MaxTokens = 8192, Temperature = 0.8, TopK = 1, TopP = 0.6 },
    };
}
