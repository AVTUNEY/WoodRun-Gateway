namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal sealed class ResponseRatelimitingEnvironment : IAsyncDisposable
{
    private ResponseRatelimitingEnvironment(ResponseRatelimitingUpstream upstream, ResponseRatelimitingRedisStub redis, ResponseRatelimitingGateway gateway)
    {
        Upstream = upstream;
        Redis = redis;
        Gateway = gateway;
    }

    public ResponseRatelimitingUpstream Upstream { get; }

    public ResponseRatelimitingRedisStub Redis { get; }

    public ResponseRatelimitingGateway Gateway { get; }

    public static async Task<ResponseRatelimitingEnvironment> StartAsync(Func<ResponseRatelimitingUpstream, ResponseRatelimitingRedisStub, string> declarativeConfig, Action<ResponseRatelimitingRedisStub>? prepareRedis = null, bool redisTls = false)
    {
        var upstream = await ResponseRatelimitingUpstream.StartAsync();
        var redis = new ResponseRatelimitingRedisStub(redisTls);
        prepareRedis?.Invoke(redis);
        var gateway = await ResponseRatelimitingGateway.StartAsync(declarativeConfig(upstream, redis));
        return new ResponseRatelimitingEnvironment(upstream, redis, gateway);
    }

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await Redis.DisposeAsync();
        await Upstream.DisposeAsync();
    }
}
