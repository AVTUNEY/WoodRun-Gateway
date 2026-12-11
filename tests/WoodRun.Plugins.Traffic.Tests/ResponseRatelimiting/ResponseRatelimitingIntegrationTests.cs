using System.Globalization;
using System.Net;
using static WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting.ResponseRatelimitingConfigs;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingIntegrationTests
{
    private const string ValidUser = "response-ratelimit-user";
    private const string InvalidUser = "some-user";
    private const string Password = "secret";
    private const string NeedsTrustedCa = "needs a TLS Redis whose certificate chains to a CA the gateway trusts (lua_ssl_trusted_certificate); the in-process stub is self-signed";
    private const string NoSsl = "no_ssl";
    private const string SslNoVerify = "ssl_no_verify";
    private const string SslVerify = "ssl_verify";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);

    [Theory(DisplayName = "Plugin: rate-limiting (integration) config.policy = redis connection pool respects database setting")]
    [InlineData(NoSsl)]
    [InlineData(SslNoVerify)]
    [InlineData(SslVerify, Skip = NeedsTrustedCa)]
    public async Task Connection_pool_respects_database_setting(string strategy)
    {
        await using var environment = await StartAsync(strategy);
        var redis = environment.Redis;
        Assert.Equal(0, redis.KeyCount(1));
        Assert.Equal(0, redis.KeyCount(2));
        Assert.Equal(0, redis.KeyCount(3));

        await AssertCountedAsync(environment, "redistest1.test", 1);
        Assert.Equal(0, redis.KeyCount(2));
        Assert.Equal(0, redis.KeyCount(3));

        await AssertCountedAsync(environment, "redistest2.test", 2);
        Assert.True(redis.KeyCount(1) > 0);
        Assert.Equal(0, redis.KeyCount(3));

        await AssertCountedAsync(environment, "redistest3.test", 3);
        Assert.True(redis.KeyCount(1) > 0);
        Assert.True(redis.KeyCount(2) > 0);
    }

    [Theory(DisplayName = "Plugin: rate-limiting (integration) config.policy = redis authenticates and executes with a valid redis user having proper ACLs")]
    [InlineData(NoSsl)]
    [InlineData(SslNoVerify)]
    [InlineData(SslVerify, Skip = NeedsTrustedCa)]
    public async Task Authenticates_with_a_valid_user(string strategy)
    {
        await using var environment = await StartAsync(strategy);

        Assert.Equal(HttpStatusCode.OK, (await environment.Gateway.GetAsync("redistest3.test", "/status/200")).Status);
    }

    [Theory(DisplayName = "Plugin: rate-limiting (integration) config.policy = redis fails to rate-limit for a redis user with missing ACLs")]
    [InlineData(NoSsl)]
    [InlineData(SslNoVerify)]
    [InlineData(SslVerify, Skip = NeedsTrustedCa)]
    public async Task Fails_for_a_user_with_missing_acls(string strategy)
    {
        await using var environment = await StartAsync(strategy);

        Assert.Equal(HttpStatusCode.InternalServerError, (await environment.Gateway.GetAsync("redistest4.test", "/status/200")).Status);
    }

    private static async Task AssertCountedAsync(ResponseRatelimitingEnvironment environment, string host, int database)
    {
        var response = await environment.Gateway.GetAsync(host, ResponseRatelimitingGateway.Limit("video=1"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(6, response.Number("x-ratelimit-limit-video-minute"));
        Assert.Equal(5, response.Number("x-ratelimit-remaining-video-minute"));

        var deadline = DateTimeOffset.UtcNow + _waitLimit;
        while (environment.Redis.KeyCount(database) == 0)
        {
            Assert.True(DateTimeOffset.UtcNow < deadline, "database " + database.ToString(CultureInfo.InvariantCulture) + " never received the increment");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    private static Task<ResponseRatelimitingEnvironment> StartAsync(string strategy)
    {
        var tls = strategy == SslNoVerify ? "\"ssl\":true,\"ssl_verify\":false,\"server_name\":\"really.really.really.does.not.exist.host.test\"," : "";
        return ResponseRatelimitingEnvironment.StartAsync(
            (upstream, redis) => Gateway(Service("echo", Echo(upstream), string.Join(',',
                Route("redistest1", "redistest1.test", RedisPlugin(redis, 1, tls)),
                Route("redistest2", "redistest2.test", RedisPlugin(redis, 2, tls)),
                Route("redistest3", "redistest3.test", RedisPlugin(redis, 3, tls, ValidUser)),
                Route("redistest4", "redistest4.test", RedisPlugin(redis, 4, tls, InvalidUser))))),
            static redis =>
            {
                redis.AddUser(ValidUser, Password);
                redis.AddUser(InvalidUser, Password, new HashSet<string>(StringComparer.Ordinal) { "get" });
            },
            redisTls: tls.Length > 0);
    }

    private static string RedisPlugin(ResponseRatelimitingRedisStub redis, int database, string tls, string? user = null)
    {
        var credentials = tls + (user is null ? "" : $"\"username\":\"{user}\",\"password\":\"{Password}\",");
        return string.Concat(
            """{"name":"response-ratelimiting","config":{"policy":"redis","fault_tolerant":false,"limits":{"video":{"minute":6}},"redis":{""",
            credentials,
            string.Create(CultureInfo.InvariantCulture, $"\"host\":\"127.0.0.1\",\"port\":{redis.Port},\"database\":{database},\"timeout\":10000"),
            "}}}");
    }
}
