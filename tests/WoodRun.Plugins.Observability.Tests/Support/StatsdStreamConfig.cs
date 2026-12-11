namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class StatsdStreamConfig
{
    public const string Message = "echo, ping, pong. echo, ping, pong. echo, ping, pong.\n";
    public const string ServiceName = "tcp-service";

    public static string Declarative(int echoPort, string plugin) => $$"""
        {"_format_version":"3.0",
         "services":[{"name":"{{ServiceName}}","url":"tcp://127.0.0.1:{{echoPort}}",
           "routes":[{"name":"tcp-route","protocols":["tcp"],"sources":[{"ip":"127.0.0.1"}],"plugins":[{{plugin}}]}]}]}
        """;
}
