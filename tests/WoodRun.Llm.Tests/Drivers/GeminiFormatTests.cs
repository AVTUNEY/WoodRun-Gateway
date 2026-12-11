using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Gemini;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class GeminiFormatTests
{
    [Fact(DisplayName = "ai-proxy: (unit) gemini format test converts to provider request format correctly")]
    public void Converts_to_the_provider_request()
    {
        var request = Fixtures.Json("unit/requests/llm-v1-chat.json");

        var converted = TestDrivers.Gemini.ToFormat(request, Model("gemini-pro"), LlmRouteTypes.Chat);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json("unit/expected-requests/gemini/llm-v1-chat.json"), converted.Value.Body);
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini format test converts from provider response format correctly")]
    public void Converts_from_the_provider_response()
    {
        var response = Fixtures.Text("unit/real-responses/gemini/llm-v1-chat.json");

        var converted = TestDrivers.Gemini.FromFormat(response, Model("gemini-pro"), LlmRouteTypes.Chat);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json("unit/expected-responses/gemini/llm-v1-chat.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini tools transforms openai tools to gemini tools GOOD")]
    public void Transforms_openai_tools()
    {
        var tools = GeminiTools.ToGemini(UnitSpecSamples.OpenAiTools["tools"]);

        JsonAssert.Same(
            """[{"function_declarations":[{"description":"Check a product is in stock.","name":"check_stock","parameters":{"properties":{"product_name":{"type":"string"}},"required":["product_name"],"type":"object"}}]}]""",
            tools!.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini tools transforms openai tools to gemini tools NO_TOOLS and NIL")]
    public void Ignores_missing_tools()
    {
        Assert.Null(GeminiTools.ToGemini(UnitSpecSamples.Chat));
        Assert.Null(GeminiTools.ToGemini(null));
    }

    [Fact(DisplayName = "ai-proxy: (unit) gemini tools transforms gemini tools to openai tools GOOD")]
    public void Transforms_gemini_tool_calls()
    {
        var converted = TestDrivers.Gemini.FromFormat(UnitSpecSamples.GeminiToolsResponse.ToJsonString(), new LlmModelConfig { Provider = LlmProviders.Gemini }, LlmRouteTypes.Chat);

        var function = JsonNode.Parse(converted.Value!)!["choices"]![0]!["message"]!["tool_calls"]![0]!["function"];
        JsonAssert.Same("""{"name":"sql_execute","arguments":"{\"product_name\":\"NewPhone\"}"}""", function!.ToJsonString());
    }

    [Fact(DisplayName = "gemini: system prompts are refused for gemini-1.0 models")]
    public void Refuses_system_prompts_on_legacy_models()
    {
        var converted = TestDrivers.Gemini.ToFormat(UnitSpecSamples.Chat, Model("gemini-1.0-pro"), LlmRouteTypes.Chat);

        Assert.Equal("error transforming to gemini://llm/v1/chat: system prompts aren't supported on gemini-1.0 models", converted.Error);
    }

    [Fact(DisplayName = "gemini: a tool message before any content fails like the reference pcall")]
    public void Fails_a_leading_tool_message()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"tool","content":"{}"}]}""")!.AsObject();

        var converted = TestDrivers.Gemini.ToFormat(request, Model("gemini-pro"), LlmRouteTypes.Chat);

        Assert.Equal("error transforming to gemini://llm/v1/chat: nil", converted.Error);
    }

    [Fact(DisplayName = "gemini: tool results and assistant function calls become function contents")]
    public void Converts_tool_round_trips()
    {
        var request = JsonNode.Parse("""
            {"messages":[{"role":"user","content":"Is it in stock?"},
             {"role":"assistant","tool_calls":[{"id":"1","type":"function","function":{"name":"check_stock","arguments":"{}"}}]},
             {"role":"tool","tool_call_id":"1","content":"yes"}]}
            """)!.AsObject();

        var converted = TestDrivers.Gemini.ToFormat(request, Model("gemini-pro"), LlmRouteTypes.Chat);

        JsonAssert.Same(
            """
            [{"role":"user","parts":[{"text":"Is it in stock?"}]},
             {"role":"function","parts":[{"function_call":{"name":"check_stock"}}]},
             {"role":"function","parts":[{"function_response":{"response":{"content":["yes"]},"name":"get_product_info"}}]}]
            """,
            converted.Value!.Body["contents"]!.ToJsonString());
    }

    [Fact(DisplayName = "gemini: a safety block fails only when a transformer plugin asked")]
    public void Reports_safety_blocks_for_transformers()
    {
        var response = """{"candidates":[{"finishReason":"SAFETY","index":0}],"usageMetadata":{"promptTokenCount":319,"totalTokenCount":319}}""";
        var model = Model("gemini-pro");

        var transformer = TestDrivers.Gemini.FromFormat(response, model, LlmRouteTypes.Chat, new HashSet<string> { GeminiResponses.RequestTransformerFilter });
        var proxy = TestDrivers.Gemini.FromFormat(response, model, LlmRouteTypes.Chat, new HashSet<string>());

        Assert.Equal("transformation failed from type gemini://llm/v1/chat: transformation generation candidate breached Gemini content safety", transformer.Error);
        JsonAssert.Same("""{"choices":{},"model":"gemini-pro","usage":{"prompt_tokens":319,"total_tokens":319}}""", proxy.Value!);
    }

    [Fact(DisplayName = "gemini: responses without candidates or with bad JSON are errors")]
    public void Reports_bad_responses()
    {
        Assert.Equal("transformation failed from type gemini://llm/v1/chat: no generation candidates received from Gemini, or max_tokens too short", TestDrivers.Gemini.FromFormat("{}", Model("gemini-pro"), LlmRouteTypes.Chat).Error);
        Assert.Equal("transformation failed from type gemini://llm/v1/chat: failed to decode response from Gemini", TestDrivers.Gemini.FromFormat("nope", Model("gemini-pro"), LlmRouteTypes.Chat).Error);
        Assert.Equal("no transformer for gemini://llm/v1/completions", TestDrivers.Gemini.ToFormat(UnitSpecSamples.Chat, Model("gemini-pro"), LlmRouteTypes.Completions).Error);
    }

    private static LlmModelConfig Model(string name) => new()
    {
        Name = name,
        Provider = LlmProviders.Gemini,
        Options = new LlmModelOptions { MaxTokens = 8192, Temperature = 0.8, TopK = 1, TopP = 0.6 },
    };
}
