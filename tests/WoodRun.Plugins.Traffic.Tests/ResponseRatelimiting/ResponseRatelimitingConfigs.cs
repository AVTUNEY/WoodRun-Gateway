namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal static class ResponseRatelimitingConfigs
{
    public const int Iterations = 6;
    public const int RedisDatabase = 1;
    public const string FirstConsumerId = "2d1b8a5e-0c43-4f7a-9e11-7a2f6b3c9d01";
    public const string SecondConsumerId = "2d1b8a5e-0c43-4f7a-9e11-7a2f6b3c9d02";
    public const string ThirdConsumerId = "2d1b8a5e-0c43-4f7a-9e11-7a2f6b3c9d03";

    public static TheoryData<string> Policies => ["local", "cluster", "redis"];

    public static string Plugin(string policy, ResponseRatelimitingRedisStub redis, string limits, string extra = "", string scope = "") =>
        $$$"""{"name":"response-ratelimiting",{{{scope}}}"config":{"fault_tolerant":false,"policy":"{{{policy}}}","redis":{"host":"127.0.0.1","port":{{{redis.Port}}},"database":{{{RedisDatabase}}}},{{{extra}}}"limits":{{{limits}}}}}""";

    public static string Service(string name, string url, string routes, string plugins = "") =>
        $$"""{"name":"{{name}}","url":"{{url}}","routes":[{{routes}}],"plugins":[{{plugins}}]}""";

    public static string Route(string name, string host, string plugins = "") =>
        $$"""{"name":"{{name}}","hosts":["{{host}}"],"plugins":[{{plugins}}]}""";

    public static string Consumer(string id, string name, string key) =>
        $$"""{"id":"{{id}}","username":"{{name}}","custom_id":"{{name}}","keyauth_credentials":[{"key":"{{key}}"}]}""";

    public static string Gateway(string services, string consumers = "", string plugins = "") =>
        $$"""{"_format_version":"3.0","consumers":[{{consumers}}],"services":[{{services}}],"plugins":[{{plugins}}]}""";

    public static string Echo(ResponseRatelimitingUpstream upstream) => $"http://127.0.0.1:{upstream.HttpPort}";

    public static string NumberedRoutes(string prefix = "test") =>
        string.Join(',', Enumerable.Range(1, Iterations).Select(index => Route($"{prefix}{index}", $"{prefix}{index}.test")));
}
