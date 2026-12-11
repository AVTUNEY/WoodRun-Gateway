namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiTransformerConfigs
{
    public const string RequestBody = """
          {
            "persons": [
              {
                "name": "Mira A",
                "age": 31
              },
              {
                "name": "Mira B",
                "age": 42
              }
            ]
          }

        """;

    public const string ExpectedFlat = """{"persons":[{"age":62,"name":"Mira A"},{"age":84,"name":"Mira B"}]}""";

    private const string Llama2 = """{"route_type":"ROUTE","auth":{"header_name":"Authorization","header_value":"Bearer token"},"model":{"name":"llama-2-7b-chat-hf","provider":"llama2","options":{"max_tokens":256,"temperature":1.0,"llama2_format":"raw","upstream_url":"http://model.test"}}}""";

    public static string SchemaLlm(string routeType) => Llama2.Replace("ROUTE", routeType, StringComparison.Ordinal);

    public static string OpenAi(string upstreamUrl, bool statistics = false, bool costs = false) => Llm("gpt-4", "openai", upstreamUrl, "Authorization", "Bearer openai-key", statistics, costs ? 10.0 : null, 0.5);

    public static string Gemini(string upstreamUrl, double cost, double temperature) => Llm("gemini-1.5-flash", "gemini", upstreamUrl, "x-goog-api-key", "123", statistics: true, cost, temperature);

    public static string Plugin(string name, string prompt, string llm, string extra = "", string? id = null) =>
        AiConfig.PluginEntry(name, string.Concat("{\"prompt\":", System.Text.Json.Nodes.JsonValue.Create(prompt).ToJsonString(), ",\"llm\":", llm, extra, "}"), id);

    private static string Llm(string model, string provider, string upstreamUrl, string header, string value, bool statistics, double? cost, double temperature)
    {
        var costs = cost is { } both ? FormattableString.Invariant($",\"input_cost\":{both:0.0},\"output_cost\":{both:0.0}") : "";
        var logging = statistics ? ",\"logging\":{\"log_payloads\":false,\"log_statistics\":true}" : ",\"logging\":{\"log_payloads\":false,\"log_statistics\":false}";
        var options = FormattableString.Invariant($$"""{"max_tokens":512,"temperature":{{temperature}},"upstream_url":"{{upstreamUrl}}"{{costs}}""");
        return $$$"""{"route_type":"llm/v1/chat"{{{logging}}},"model":{"name":"{{{model}}}","provider":"{{{provider}}}","options":{{{options}}}}},"auth":{"header_name":"{{{header}}}","header_value":"{{{value}}}"}}""";
    }
}
