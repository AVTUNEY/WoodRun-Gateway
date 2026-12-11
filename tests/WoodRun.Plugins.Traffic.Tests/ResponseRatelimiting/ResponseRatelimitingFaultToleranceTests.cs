using System.Net;
using System.Net.Sockets;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingConfigs;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingLimitCheck;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingFaultToleranceTests
{
    private const string PendingInReference = "pending in the reference spec: fault tolerance tests for cluster policy temporarily disabled";

    [Fact(DisplayName = "Plugin: response-ratelimiting (fault tolerance) with policy: cluster does not work if an error occurs", Skip = PendingInReference)]
    public async Task Cluster_does_not_work_if_an_error_occurs()
    {
        await using var environment = await StartClusterAsync();
        var gateway = environment.Gateway;
        var response = await gateway.GetAsync("failtest1.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(Iterations, response.Number(LimitVideoSecond));
        Assert.Equal(Iterations, response.Number(RemainingVideoSecond));

        gateway.ClusterCounters.TableDropped = true;

        response = await gateway.GetAsync("failtest1.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Contains("An unexpected error occurred", response.Message, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: response-ratelimiting (fault tolerance) with policy: cluster keeps working if an error occurs", Skip = PendingInReference)]
    public async Task Cluster_keeps_working_if_an_error_occurs()
    {
        await using var environment = await StartClusterAsync();
        var gateway = environment.Gateway;
        var response = await gateway.GetAsync("failtest2.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(Iterations, response.Number(LimitVideoSecond));
        Assert.Equal(Iterations, response.Number(RemainingVideoSecond));

        gateway.ClusterCounters.TableDropped = true;

        response = await gateway.GetAsync("failtest2.test", ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.False(response.Headers.ContainsKey(LimitVideoSecond));
        Assert.False(response.Headers.ContainsKey(RemainingVideoSecond));
    }

    [Theory]
    [InlineData("failtest1.test", HttpStatusCode.InternalServerError)]
    [InlineData("failtest2.test", HttpStatusCode.OK)]
    public async Task Cluster_storage_errors_follow_fault_tolerant(string host, HttpStatusCode expected)
    {
        await using var environment = await StartClusterAsync();
        environment.Gateway.ClusterCounters.TableDropped = true;

        var response = await environment.Gateway.GetAsync(host, ResponseRatelimitingGateway.Limit("video=1"));

        Assert.Equal(expected, response.Status);
        Assert.False(response.Headers.ContainsKey(LimitVideoSecond));
    }

    [Fact(DisplayName = "Plugin: response-ratelimiting (fault tolerance) with policy: redis does not work if an error occurs")]
    public async Task Redis_does_not_work_if_an_error_occurs()
    {
        await using var environment = await StartRedisAsync();

        var response = await environment.Gateway.GetAsync("failtest3.test", "/status/200");

        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Contains("An unexpected error occurred", response.Message, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: response-ratelimiting (fault tolerance) with policy: redis keeps working if an error occurs")]
    public async Task Redis_keeps_working_if_an_error_occurs()
    {
        await using var environment = await StartRedisAsync();

        var response = await environment.Gateway.GetAsync("failtest4.test", "/status/200");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.False(response.Headers.ContainsKey(LimitVideoSecond));
        Assert.False(response.Headers.ContainsKey(RemainingVideoSecond));
    }

    private static Task<ResponseRatelimitingEnvironment> StartClusterAsync() =>
        ResponseRatelimitingEnvironment.StartAsync((upstream, redis) => Gateway(Service("echo", Echo(upstream), string.Join(',',
            Route("failtest1", "failtest1.test", Plugin("cluster", redis, """{"video":{"second":6}}""")),
            Route("failtest2", "failtest2.test", Plugin("cluster", redis, """{"video":{"second":6}}""").Replace("\"fault_tolerant\":false", "\"fault_tolerant\":true", StringComparison.Ordinal))))));

    private static Task<ResponseRatelimitingEnvironment> StartRedisAsync()
    {
        var closedPort = ClosedPort();
        string Unreachable(bool faultTolerant) =>
            string.Concat(
                """{"name":"response-ratelimiting","config":{"fault_tolerant":""",
                faultTolerant ? "true" : "false",
                ""","policy":"redis","redis":{"host":"127.0.0.1","port":""",
                closedPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
                """},"limits":{"video":{"second":6}}}}""");
        return ResponseRatelimitingEnvironment.StartAsync((upstream, _) => Gateway(Service("echo", Echo(upstream), string.Join(',',
            Route("failtest3", "failtest3.test", Unreachable(faultTolerant: false)),
            Route("failtest4", "failtest4.test", Unreachable(faultTolerant: true))))));
    }

    private static int ClosedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
