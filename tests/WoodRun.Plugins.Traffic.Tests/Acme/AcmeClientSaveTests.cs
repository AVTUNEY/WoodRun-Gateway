using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeClientSaveTests
{
    private const string Host = "test1.test";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (client.save) creates new cert: returns no error, creates new sni and new certificate")]
    public async Task Creates_new_certificate_and_sni()
    {
        var (database, context, _, _) = await SeededAsync();
        var (key, cert) = AcmeCertificates.NewCertKeyPair();

        Assert.Null(await AcmeCertKeys.SaveDaoAsync(context, "test2.test", key, cert, Token));

        var sni = (await database.SelectByFieldAsync("snis", "name", "test2.test", Token)).Entity!;
        var certificateId = sni["certificate"]!["id"]!.GetValue<string>();
        var certificate = (await database.SelectAsync("certificates", certificateId, Token)).Entity!;
        Assert.Equal(key, certificate["key"]!.GetValue<string>());
        Assert.Equal(cert, certificate["cert"]!.GetValue<string>());
        Assert.Equal("""["managed-by-acme"]""", sni["tags"]!.ToJsonString());
    }

    [Fact(DisplayName = "Plugin: acme (client.save) update: updates existing sni, creates new certificate, deletes old certificate")]
    public async Task Updates_existing_sni()
    {
        var (database, context, sniId, oldCertificateId) = await SeededAsync();
        var (key, cert) = AcmeCertificates.NewCertKeyPair();

        Assert.Null(await AcmeCertKeys.SaveDaoAsync(context, Host, key, cert, Token));

        var sni = (await database.SelectByFieldAsync("snis", "name", Host, Token)).Entity!;
        var certificateId = sni["certificate"]!["id"]!.GetValue<string>();
        Assert.Equal(sniId, sni["id"]!.GetValue<string>());
        Assert.NotEqual(oldCertificateId, certificateId);
        var certificate = (await database.SelectAsync("certificates", certificateId, Token)).Entity!;
        Assert.Equal(key, certificate["key"]!.GetValue<string>());
        Assert.Equal(cert, certificate["cert"]!.GetValue<string>());
        var old = await database.SelectAsync("certificates", oldCertificateId, Token);
        Assert.Null(old.Error);
        Assert.Null(old.Entity);
    }

    private static async Task<(AcmeMemoryEntityStorage Database, AcmeContext Context, string SniId, string CertificateId)> SeededAsync()
    {
        var database = new AcmeMemoryEntityStorage(TimeProvider.System);
        var runtime = new AcmeRuntime(PluginServices.Default with { Storage = database });
        var (key, cert) = AcmeCertificates.NewCertKeyPair();
        var tags = new JsonArray("managed-by-acme");
        var certificate = (await database.InsertAsync("certificates", new JsonObject { ["cert"] = cert, ["key"] = key, ["tags"] = tags.DeepClone() }, null, Token)).Entity!;
        var certificateId = certificate["id"]!.GetValue<string>();
        var sni = (await database.InsertAsync("snis", new JsonObject { ["name"] = Host, ["certificate"] = new JsonObject { ["id"] = certificateId }, ["tags"] = tags }, null, Token)).Entity!;
        return (database, runtime.Context(), sni["id"]!.GetValue<string>(), certificateId);
    }
}
