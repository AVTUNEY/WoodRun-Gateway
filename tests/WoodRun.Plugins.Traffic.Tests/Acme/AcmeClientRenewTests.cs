using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeClientRenewTests
{
    private const string Host = "test1.test";
    private const string HostNotExpired = "test2.test";
    private const double ThirtyDays = 30 * 86400;

    private static readonly (string Key, string Cert) _expired = AcmeCertificates.NewCertKeyPair(DateTimeOffset.UtcNow.AddSeconds(-23333));
    private static readonly (string Key, string Cert) _notExpired = AcmeCertificates.NewCertKeyPair(DateTimeOffset.UtcNow.AddDays(365));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (client.renew) [#off] deletes renew config is cert is deleted")]
    public async Task Deletes_renew_config_when_cert_is_deleted()
    {
        var context = AcmeClientConfigs.Runtime(dbless: true).Context();
        var storage = await AcmeClientConfigs.StorageAsync(context, AcmeClientConfigs.Proper);
        var host = "dne.example.test";
        var renew = new JsonObject { ["host"] = host, ["expire_at"] = context.Now - 23333 };
        Assert.Null(await storage.SetAsync(AcmeReservedWords.RenewKeyPrefix + host, AcmeClientConfigs.Encode(renew), null, Token));

        await AcmeRenewal.RenewStorageAsync(context, AcmeClientConfigs.Proper, Token);

        var read = await storage.GetAsync(AcmeReservedWords.RenewKeyPrefix + host, Token);
        Assert.Null(read.Error);
        Assert.Null(read.Value);
    }

    [Fact(DisplayName = "Plugin: acme (client.renew) [#off] renews a certificate when it's expired")]
    public async Task Renews_expired_certificate() => Assert.True(await DueAsync(Host, _expired));

    [Fact(DisplayName = "Plugin: acme (client.renew) [#off] does not renew a certificate when it's not expired")]
    public async Task Keeps_valid_certificate() => Assert.False(await DueAsync(HostNotExpired, _notExpired));

    [Fact(DisplayName = "Plugin: acme (client.renew) [#off] calling handler.renew with a false argument should be successful")]
    public async Task Renew_without_hosts_succeeds()
    {
        var definition = new AcmeDefinition(PluginServices.Default);
        definition.Runtime.Current = AcmeClientConfigs.Proper with { Domains = ["example.com"] };

        await definition.RenewAsync();

        Assert.NotNull(definition.Runtime.Current);
    }

    private static async Task<bool> DueAsync(string host, (string Key, string Cert) pair)
    {
        var context = AcmeClientConfigs.Runtime(dbless: true).Context();
        var storage = await AcmeClientConfigs.StorageAsync(context, AcmeClientConfigs.Proper);
        var stored = new JsonObject { ["cert"] = pair.Cert, ["key"] = pair.Key };
        Assert.Null(await storage.SetAsync(AcmeReservedWords.CertKeyKeyPrefix + host, AcmeClientConfigs.Encode(stored), null, Token));

        var (certKey, error) = await AcmeCertKeys.LoadAsync(context, AcmeClientConfigs.Proper, host, Token);

        Assert.Null(error);
        Assert.NotNull(certKey);
        Assert.Equal(pair.Cert, certKey.Cert);
        Assert.Equal(pair.Key, certKey.Key);
        return AcmeRenewal.CheckExpire(certKey.Cert, ThirtyDays, context.Now, context.Runtime.Logger);
    }
}
