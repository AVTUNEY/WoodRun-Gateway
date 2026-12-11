using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Data.Postgres.Tests.Acme;

public sealed class AcmeClientSavePostgresTests(PostgresServer server)
{
    private const string Host = "test1.test";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (client.save) [#postgres] creates new cert and updates an existing sni")]
    public async Task Saves_certificates_and_snis()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        var database = gateway.Storage;
        var context = gateway.Definition.Runtime.Context();
        var (oldKey, oldCert) = NewCertKeyPair();
        var oldCertificate = (await database.InsertAsync("certificates", new JsonObject { ["cert"] = oldCert, ["key"] = oldKey, ["tags"] = new JsonArray("managed-by-acme") }, null, Token)).Entity!;
        var oldCertificateId = oldCertificate["id"]!.GetValue<string>();
        var sni = (await database.InsertAsync("snis", new JsonObject { ["name"] = Host, ["certificate"] = new JsonObject { ["id"] = oldCertificateId }, ["tags"] = new JsonArray("managed-by-acme") }, null, Token)).Entity!;

        var (newKey, newCert) = NewCertKeyPair();
        Assert.Null(await AcmeCertKeys.SaveDaoAsync(context, "test2.test", newKey, newCert, Token));
        var created = (await database.SelectByFieldAsync("snis", "name", "test2.test", Token)).Entity!;
        var createdCertificate = (await database.SelectAsync("certificates", created["certificate"]!["id"]!.GetValue<string>(), Token)).Entity!;
        Assert.Equal(newKey, createdCertificate["key"]!.GetValue<string>());
        Assert.Equal(newCert, createdCertificate["cert"]!.GetValue<string>());

        var (updateKey, updateCert) = NewCertKeyPair();
        Assert.Null(await AcmeCertKeys.SaveDaoAsync(context, Host, updateKey, updateCert, Token));
        var updated = (await database.SelectByFieldAsync("snis", "name", Host, Token)).Entity!;
        Assert.Equal(sni["id"]!.GetValue<string>(), updated["id"]!.GetValue<string>());
        Assert.NotEqual(oldCertificateId, updated["certificate"]!["id"]!.GetValue<string>());
        var updatedCertificate = (await database.SelectAsync("certificates", updated["certificate"]!["id"]!.GetValue<string>(), Token)).Entity!;
        Assert.Equal(updateKey, updatedCertificate["key"]!.GetValue<string>());
        Assert.Equal(updateCert, updatedCertificate["cert"]!.GetValue<string>());
        var deleted = await database.SelectAsync("certificates", oldCertificateId, Token);
        Assert.Null(deleted.Error);
        Assert.Null(deleted.Entity);
    }

    private static (string Key, string Cert) NewCertKeyPair()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var certificate = new CertificateRequest("CN=acme.test", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        return (key.ExportPkcs8PrivateKeyPem(), certificate.ExportCertificatePem());
    }
}
