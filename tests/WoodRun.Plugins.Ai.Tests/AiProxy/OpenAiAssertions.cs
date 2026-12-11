using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class OpenAiAssertions
{
    public static JsonNode ExpectedChatStats { get; } = JsonNode.Parse("""
        {"meta":{"plugin_id":"6e7c40f6-ce96-48e4-a366-d109c169e444","provider_name":"openai","request_model":"gpt-3.5-turbo","response_model":"gpt-3.5-turbo-0613","llm_latency":1},
         "usage":{"prompt_tokens":25,"completion_tokens":12,"total_tokens":37,"time_per_token":1,"cost":0.00037}}
        """)!;

    public static async Task<JsonNode> GoodChatAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("chatcmpl-8T6YwgvjQVVnGbJ2w8hpOA17SeNy2", json["id"]!.GetValue<string>());
        Assert.Equal("gpt-3.5-turbo-0613", json["model"]!.GetValue<string>());
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        AiJson.Same(JsonNode.Parse("""{"content":"The sum of 1 + 1 is 2.","role":"assistant"}"""), json["choices"]![0]!["message"]);
        return json;
    }

    public static async Task GoodCompletionAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("cmpl-8TBeaJVQIhE9kHEJbk1RnKzgFxIqN", json["id"]!.GetValue<string>());
        Assert.Equal("gpt-3.5-turbo-instruct", json["model"]!.GetValue<string>());
        Assert.Equal("text_completion", json["object"]!.GetValue<string>());
        Assert.Equal("\n\nI am a language model AI created by OpenAI. I can answer questions", json["choices"]![0]!["text"]!.GetValue<string>());
    }
}
