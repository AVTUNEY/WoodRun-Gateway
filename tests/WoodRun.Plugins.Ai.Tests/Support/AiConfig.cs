namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiConfig
{
    public const string HeaderAuth = """{"header_name":"Authorization","header_value":"Bearer openai-key"}""";

    public static string Declarative(params IEnumerable<string> routes) =>
        $$"""{"_format_version":"3.0","services":[{"name":"empty_service","url":"http://localhost:8080/","routes":[{{string.Join(',', routes)}}]}]}""";

    public static string Declarative(Uri serviceUrl, params IEnumerable<string> routes) =>
        $$"""{"_format_version":"3.0","services":[{"name":"echo_service","url":"{{serviceUrl}}","routes":[{{string.Join(',', routes)}}]}]}""";

    public static string PluginEntry(string name, string config, string? id = null) =>
        id is null
            ? string.Concat("{\"name\":\"", name, "\",\"config\":", config, "}")
            : string.Concat("{\"id\":\"", id, "\",\"name\":\"", name, "\",\"config\":", config, "}");

    public static string Route(string path, params IEnumerable<string> plugins) =>
        $$"""{"name":"{{RouteName(path)}}","paths":["{{path}}"],"protocols":["http","https"],"snis":["example.test"],"strip_path":true,"plugins":[{{string.Join(',', plugins)}}]}""";

    public static string AiProxy(string config, string? id = null) =>
        id is null
            ? string.Concat("{\"name\":\"ai-proxy\",\"config\":", config, "}")
            : string.Concat("{\"id\":\"", id, "\",\"name\":\"ai-proxy\",\"config\":", config, "}");

    public static string FileLog(string path) => string.Concat("{\"name\":\"file-log\",\"config\":{\"path\":\"", path, "\"}}");

    public static string Plugin(string routeType, string auth, string model, string logging = """{"log_payloads":false,"log_statistics":false}""", string extra = "") =>
        string.Concat("{\"route_type\":\"", routeType, "\",\"auth\":", auth, ",\"model\":", model, ",\"logging\":", logging, extra, "}");

    public static string Model(string? name, string upstreamUrl, bool costs = false)
    {
        var nameField = name is null ? "" : $"\"name\":\"{name}\",";
        var costFields = costs ? ",\"input_cost\":10.0,\"output_cost\":10.0" : "";
        return string.Concat("{", nameField, "\"provider\":\"openai\",\"options\":{\"max_tokens\":256,\"temperature\":1.0,\"upstream_url\":\"", upstreamUrl, "\"", costFields, "}}");
    }

    private static string RouteName(string path) => path.Trim('/').Replace('/', '-');
}
