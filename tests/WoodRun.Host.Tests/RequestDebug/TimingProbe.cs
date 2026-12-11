using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Redis;

namespace WoodRun.Host.Tests.RequestDebug;

internal sealed class TimingProbe(PluginServices services, Uri address, int redisPort, SocketProbe sockets) : IPluginHandler, IAccessPhase, IHeaderFilterPhase
{
    public async ValueTask AccessAsync(PluginContext context)
    {
        context.ServiceRequest.EnableBuffering();
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        using var response = await services.HttpClient.SendAsync(request, context.Http.RequestAborted);
        response.EnsureSuccessStatusCode();
        await sockets.RunAsync(services, context.Http.RequestAborted);
        var settings = new RedisSettings { Host = "127.0.0.1", Port = redisPort };
        var reply = await services.Redis.UseAsync(settings, PingAsync, context.Http.RequestAborted);
        Assert.Equal("PONG", reply.Text);
    }

    public void HeaderFilter(PluginContext context) =>
        context.Response.SetHeader("X-Probe-Body-Length", context.ServiceResponse.GetRawBody()!.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static Task<RedisReply> PingAsync(RedisConnection connection) => connection.SendAsync(["PING"], TestContext.Current.CancellationToken);
}
