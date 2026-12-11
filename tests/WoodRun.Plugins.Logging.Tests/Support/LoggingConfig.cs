namespace WoodRun.Plugins.Logging.Tests.Support;

internal static class LoggingConfig
{
    public const string StreamListen = "127.0.0.1:0, 127.0.0.1:0 ssl";

    public static string Plugin(string name, string config, string protocols = "") =>
        $$"""{"name":"{{name}}",{{protocols}}"config":{{config}}}""";

    public static string Http(int upstreamPort, string host, params string[] plugins) =>
        Service("http-service", $"http://127.0.0.1:{upstreamPort}", $$"""{"name":"logged","hosts":["{{host}}"],"plugins":[{{string.Join(',', plugins)}}]}""");

    public static string Grpc(int upstreamPort, bool tls, string host, string plugin, bool explicitProtocols = true)
    {
        var scheme = tls ? "grpcs" : "grpc";
        var protocols = explicitProtocols ? $$"""
            "protocols":["{{scheme}}"],
            """ : "";
        return Service(scheme + "-service", $"{scheme}://127.0.0.1:{upstreamPort}", $$"""{"name":"grpc-logged",{{protocols}}"hosts":["{{host}}"],"plugins":[{{plugin}}]}""");
    }

    public static string Stream(int upstreamPort, string protocol, string plugin)
    {
        var scheme = protocol == "tls" ? "tls" : "tcp";
        var match = protocol == "tls" ? """
            "snis":["this-is-needed.test"]
            """ : """
            "sources":[{"ip":"127.0.0.1"}]
            """;
        return Service(scheme, $"{scheme}://127.0.0.1:{upstreamPort}", $$"""{"name":"{{scheme}}-route","protocols":["{{protocol}}"],{{match}},"plugins":[{{plugin}}]}""");
    }

    private static string Service(string name, string url, string route) =>
        $$"""{"_format_version":"3.0","services":[{"name":"{{name}}","url":"{{url}}","routes":[{{route}}]}]}""";
}
