using System.Security.Cryptography;
using System.Text.Json.Nodes;
using WoodRun.Core.Snapshots;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeClientCreateAccountTests
{
    private const string KeyId = "123";
    private const string KeySetName = "key_set_foo";
    private const string KeySetId = "4a0e7b5d-0f3e-4c84-9d1c-6a0f3b1e2d11";

    private static readonly (string Public, string Private) _pem = AcmeCertificates.RsaPemPair();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory(DisplayName = "create with preconfigured account_key with key_set: persists account, then skips persisting existing account")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Persists_preconfigured_key_with_key_set(bool dbless)
    {
        var config = AcmeClientConfigs.Proper with { AccountKey = new AcmeAccountKeyConfig { KeyId = KeyId, KeySet = KeySetName } };
        var context = AcmeClientConfigs.Runtime(dbless).Context(Snapshot(withKeySet: true));

        Assert.Null(await AcmeAccounts.CreateAsync(context, config, Token));
        Assert.Equal(_pem.Private, await PersistedKeyAsync(context, config));

        Assert.Null(await AcmeAccounts.CreateAsync(context, config, Token));
        Assert.Equal(_pem.Private, await PersistedKeyAsync(context, config));
    }

    [Theory(DisplayName = "create with preconfigured account_key without key_set: persists account")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Persists_preconfigured_key_without_key_set(bool dbless)
    {
        var config = AcmeClientConfigs.Proper with { AccountKey = new AcmeAccountKeyConfig { KeyId = KeyId } };
        var context = AcmeClientConfigs.Runtime(dbless).Context(Snapshot(withKeySet: false));

        Assert.Null(await AcmeAccounts.CreateAsync(context, config, Token));

        Assert.Equal(_pem.Private, await PersistedKeyAsync(context, config));
    }

    [Theory(DisplayName = "create with generated account_key: persists account, then skips persisting existing account")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Persists_generated_key_once(bool dbless)
    {
        var context = AcmeClientConfigs.Runtime(dbless).Context();

        Assert.Null(await AcmeAccounts.CreateAsync(context, AcmeClientConfigs.Proper, Token));
        var generated = await PersistedKeyAsync(context, AcmeClientConfigs.Proper);
        using var rsa = RSA.Create();
        rsa.ImportFromPem(generated);
        Assert.Equal(AcmeKeys.AccountKeyBits, rsa.KeySize);

        Assert.Null(await AcmeAccounts.CreateAsync(context, AcmeClientConfigs.Proper, Token));
        Assert.Equal(generated, await PersistedKeyAsync(context, AcmeClientConfigs.Proper));
    }

    [Fact(DisplayName = "create with preconfigured account_key reports a missing key set")]
    public async Task Reports_missing_key_set()
    {
        var config = AcmeClientConfigs.Proper with { AccountKey = new AcmeAccountKeyConfig { KeyId = KeyId, KeySet = "missing" } };

        var error = await AcmeAccounts.CreateAsync(AcmeClientConfigs.Runtime(true).Context(Snapshot(withKeySet: false)), config, Token);

        Assert.StartsWith("could not load keyset: ", error, StringComparison.Ordinal);
    }

    private static async Task<string?> PersistedKeyAsync(AcmeContext context, AcmeConfig config)
    {
        var storage = await AcmeClientConfigs.StorageAsync(context, config);
        var account = await storage.GetAsync(AcmeAccounts.Name(config), Token);
        Assert.Null(account.Error);
        Assert.NotNull(account.Value);
        return JsonNode.Parse(account.Value)!["key"]!.GetValue<string>();
    }

    private static ConfigSnapshot Snapshot(bool withKeySet)
    {
        var key = new JsonObject
        {
            ["name"] = "Test PEM",
            ["kid"] = KeyId,
            ["pem"] = new JsonObject { ["private_key"] = _pem.Private, ["public_key"] = _pem.Public },
        };
        var config = new JsonObject { ["_format_version"] = "3.0" };
        if (withKeySet)
        {
            key["set"] = KeySetId;
            config["key_sets"] = new JsonArray(new JsonObject { ["id"] = KeySetId, ["name"] = KeySetName });
        }

        config["keys"] = new JsonArray(key);
        return AcmeSnapshots.Build(config.ToJsonString());
    }
}
