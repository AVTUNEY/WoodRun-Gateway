namespace WoodRun.Plugins.Auth.Tests.Support;

internal static class HmacAccessConfig
{
    public const string ConsumerId = "c0000000-0000-4000-8000-000000000001";
    public const string AnonymousId = "c0000000-0000-4000-8000-000000000002";
    public const string MissingAnonymousId = "c0000000-0000-4000-8000-0000000000ff";
    public const string Secret = "secret";

    public static string Build(int httpPort, int grpcPort)
    {
        var routes = string.Join(",",
            Route(1, """{"clock_skew":3000,"realm":"test-realm"}"""),
            Route(2, Anonymous(AnonymousId)),
            Route(3, Anonymous(MissingAnonymousId)),
            Route(4, """{"clock_skew":3000,"validate_request_body":true}"""),
            Route(5, """{"clock_skew":3000,"enforce_headers":["date","request-line"],"validate_request_body":true}"""),
            Route(6, """{"clock_skew":3000,"enforce_headers":["date","request-line"],"algorithms":["hmac-sha1","hmac-sha256"],"validate_request_body":true}"""),
            Route(7, Anonymous("no-body")),
            Route(8, """{"clock_skew":3000,"hide_credentials":true}"""));
        return $$$"""
            {"_format_version":"3.0",
             "consumers":[
               {"id":"{{{ConsumerId}}}","username":"bob","custom_id":"1234",
                "hmacauth_credentials":[{"username":"bob","secret":"{{{Secret}}}"}]},
               {"id":"{{{AnonymousId}}}","username":"no-body"}],
             "services":[
               {"name":"mock","url":"http://127.0.0.1:{{{httpPort}}}","routes":[{{{routes}}}]},
               {"name":"grpc","url":"grpc://127.0.0.1:{{{grpcPort}}}","routes":[
                 {"name":"grpc","protocols":["grpc"],"paths":["/hello.HelloService/"],
                  "plugins":[{"name":"hmac-auth","config":{"clock_skew":3000}}]}]}]}
            """;
    }

    public static string Host(int route) => route == 1 ? "hmacauth.test" : $"hmacauth{route}.test";

    private static string Anonymous(string consumer) => $$"""{"anonymous":"{{consumer}}","clock_skew":3000}""";

    private static string Route(int route, string config) =>
        $$$"""{"name":"route{{{route}}}","hosts":["{{{Host(route)}}}"],"plugins":[{"name":"hmac-auth","config":{{{config}}}}]}""";
}
