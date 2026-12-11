using System.Text.Json.Nodes;

namespace WoodRun.Llm.Tests.Support;

internal static class UnitSpecSamples
{
    public static JsonObject Chat => Parse("""{"messages":[{"role":"system","content":"You are a mathematician."},{"role":"assistant","content":"What is 1 + 1?"}]}""");

    public static JsonObject ChatWithGuardrails => Parse("""
        {"messages":[{"role":"system","content":"You are a mathematician."},{"role":"assistant","content":"What is 1 + 1?"}],
         "guardrailConfig":{"guardrailIdentifier":"yu5xwvfp4sud","guardrailVersion":"1","trace":"enabled"}}
        """);

    public static JsonObject OpenAiTools => Parse("""
        {"messages":[{"role":"user","content":"Is the NewPhone in stock?"}],
         "tools":[{"function":{"parameters":{"type":"object","properties":{"product_name":{"type":"string"}},"required":["product_name"]},"name":"check_stock","description":"Check a product is in stock."},"type":"function"}]}
        """);

    public static JsonObject MultimodalImageUrl => Multimodal("https://example.local/image.jpg");

    public static JsonObject MultimodalImageBase64 => Multimodal("data:image/png;base64,Y2F0X3BuZ19oZXJlX2xvbAo=");

    public static JsonObject GeminiToolsResponse => Parse("""
        {"candidates":[{"content":{"role":"model","parts":[{"functionCall":{"name":"sql_execute","args":{"product_name":"NewPhone"}}}]},"finishReason":"STOP"}]}
        """);

    public static JsonObject BedrockToolsResponse => Parse("""
        {"metrics":{"latencyMs":3781},
         "output":{"message":{"content":[{"text":"Certainly! To calculate the sum of 121, 212, and 313, we can use the \"sumArea\" function that's available to us."},{"toolUse":{"input":{"areas":[121,212,313]},"name":"sumArea","toolUseId":"tooluse_4ZakZPY9SiWoKWrAsY7_eg"}}],"role":"assistant"}},
         "stopReason":"tool_use","usage":{"inputTokens":410,"outputTokens":115,"totalTokens":525}}
        """);

    private static JsonObject Multimodal(string url) => Parse("""
        {"messages":[
          {"role":"user","content":[{"type":"text","text":"What is in this picture?"},{"type":"image_url","image_url":{"url":"IMAGE_URL"}}]},
          {"role":"assistant","content":[{"type":"text","text":"A picture of a cat."}]},
          {"role":"user","content":[{"type":"text","text":"Now draw it wearing a party-hat."}]}]}
        """.Replace("IMAGE_URL", url, StringComparison.Ordinal));

    private static JsonObject Parse(string json) => JsonNode.Parse(json)!.AsObject();
}
