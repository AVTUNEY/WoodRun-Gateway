using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingConfigs;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal static class ResponseRatelimitingAccessSetup
{
    public static Task<ResponseRatelimitingEnvironment> StartAsync(string policy) =>
        ResponseRatelimitingEnvironment.StartAsync((upstream, redis) => Config(policy, upstream, redis));

    private static string Config(string policy, ResponseRatelimitingUpstream upstream, ResponseRatelimitingRedisStub redis)
    {
        string Limits(string limits, string extra = "") => Plugin(policy, redis, limits, extra);
        var routes = string.Join(',',
            Route("route1", "test1.test", Limits("""{"video":{"second":6}}""")),
            Route("route2", "test2.test", Limits("""{"video":{"second":12,"minute":24},"image":{"second":6}}""")),
            Route("route3", "test3.test", """{"name":"key-auth"},""" + Limits("""{"video":{"second":3}}""")),
            Route("route4", "test4.test", Limits("""{"video":{"second":14},"image":{"second":6}}""")),
            Route("route7", "test7.test", Limits("""{"video":{"second":6,"minute":12},"image":{"second":4}}""", "\"block_on_first_violation\":true,")),
            Route("route8", "test8.test", Limits("""{"video":{"second":6,"minute":12},"image":{"second":5}}""")),
            Route("route9", "test9.test", Limits("""{"video":{"second":6}}""", "\"hide_client_headers\":true,")));
        var services = string.Join(',',
            Service("echo", Echo(upstream), routes),
            Service("service10", Echo(upstream), Route("service10-1", "test-service1.test") + "," + Route("service10-2", "test-service2.test"), Limits("""{"video":{"second":6}}""")),
            Service("grpc", $"grpc://127.0.0.1:{upstream.GrpcPort}", """{"name":"grpc","protocols":["grpc"],"paths":["/hello.HelloService/"]}""", Limits("""{"video":{"second":6}}""")));
        var consumers = Consumer(FirstConsumerId, "provider_123", "apikey123") + "," + Consumer(SecondConsumerId, "provider_124", "apikey124");
        var consumerPlugin = Plugin(policy, redis, """{"video":{"second":4}}""", scope: $$"""
            "route":"route3","consumer":"{{FirstConsumerId}}",
            """);
        return Gateway(services, consumers, consumerPlugin);
    }
}
