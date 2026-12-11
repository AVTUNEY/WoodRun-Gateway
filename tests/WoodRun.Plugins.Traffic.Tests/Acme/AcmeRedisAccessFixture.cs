using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Plugins.Traffic.Acme;
using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeRedisAccessFixture : IAsyncLifetime
{
    public const string Domain = "mydomain.test";
    public const string Namespace = "namespace1";

    private AcmeFakeRedis? _redis;
    private AcmeGateway? _gateway;

    internal AcmeGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _redis = AcmeFakeRedis.Start();
        _gateway = await AcmeGateway.StartAsync(Declaration(""));
        var token = TestContext.Current.CancellationToken;
        Assert.Null(await new AcmeRedisStorage(new AcmeRedisOptions { Port = _redis.Port }, NullLogger.Instance).SetAsync(DummyId + "#http-01", "default", null, token));
        Assert.Null(await new AcmeRedisStorage(new AcmeRedisOptions { Port = _redis.Port, Namespace = Namespace }, NullLogger.Instance).SetAsync(DummyId + "#http-01", Namespace, null, token));
    }

    public string Declaration(string @namespace) => Gateway($$$"""
        {"account_email":"test@test.com","api_uri":"https://api.acme.org","domains":["{{{Domain}}}"],"storage":"redis",
         "storage_config":{"redis":{"host":"127.0.0.1","port":{{{_redis!.Port}}},"extra_options":{"namespace":"{{{@namespace}}}"} } } }
        """);

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_redis is not null)
        {
            await _redis.DisposeAsync();
        }
    }
}
