namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class ZipkinConfigs
{
    public const string HttpService = "http-service";
    public const string AllProtocols = """
        "protocols":["http","https","tcp","tls","grpc","grpcs"],
        """;

    public static string Plugin(string config, string protocols = "") =>
        $$"""{"name":"zipkin",{{protocols}}"config":{{config}}}""";

    public static string Route(string name, string host, string extra = "", params string[] plugins) =>
        $$"""{"name":"{{name}}","hosts":["{{host}}"],{{extra}}"plugins":[{{string.Join(',', plugins)}}]}""";

    public static string Service(string name, string url, params string[] routes) =>
        $$"""{"name":"{{name}}","url":"{{url}}","routes":[{{string.Join(',', routes)}}]}""";

    public static string Document(IEnumerable<string> services, IEnumerable<string> plugins) =>
        $$"""{"_format_version":"3.0","services":[{{string.Join(',', services)}}],"plugins":[{{string.Join(',', plugins)}}]}""";

    public static string HttpUrl(int port, string path = "") => $"http://127.0.0.1:{port}{path}";

    public static string Single(int upstreamPort, string globalPlugin, string host = "http-route") =>
        Document([Service(HttpService, HttpUrl(upstreamPort), Route("http-route-main", host, "\"preserve_host\":true,"))], [globalPlugin]);
}
