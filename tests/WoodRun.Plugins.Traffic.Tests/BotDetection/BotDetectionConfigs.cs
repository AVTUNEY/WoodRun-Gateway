namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

internal static class BotDetectionConfigs
{
    public const string HelloWorld = "HelloWorld";
    public const string Facebook = "facebookexternalhit/1.1";
    public const string Chrome = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_11_5) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/50.0.2661.102 Safari/537.36";
    public const string Curl = "curl/7.43.0";
    public const string Googlebot = "Googlebot/2.1 (+http://www.google.com/bot.html)";

    public static string Plugin(string config = "{}") => $$"""{"name":"bot-detection","config":{{config}}}""";

    public static string Route(string host, string plugin) => $$"""{"hosts":["{{host}}"],"plugins":[{{plugin}}]}""";

    public static string GrpcRoute(string host, string plugin) =>
        $$"""{"protocols":["grpc"],"paths":["/hello.HelloService/"],"hosts":["{{host}}"],"plugins":[{{plugin}}]}""";

    public static string Gateway(BotDetectionUpstream upstream, IEnumerable<string> httpRoutes, IEnumerable<string> grpcRoutes, string globalPlugins = "") => $$"""
        {"_format_version":"3.0",
         "plugins":[{{globalPlugins}}],
         "services":[
           {"name":"http","url":"http://127.0.0.1:{{upstream.HttpPort}}","routes":[{{string.Join(',', httpRoutes)}}]},
           {"name":"grpc1","url":"grpc://127.0.0.1:{{upstream.GrpcPort}}","routes":[{{string.Join(',', grpcRoutes)}}]}]}
        """;
}
