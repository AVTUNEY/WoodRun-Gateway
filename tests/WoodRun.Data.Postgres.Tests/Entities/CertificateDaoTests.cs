using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Entities;
using WoodRun.Schema.Errors;
using static WoodRun.Data.Postgres.Tests.Entities.EntityDaoTestBed;

namespace WoodRun.Data.Postgres.Tests.Entities;

public sealed class CertificateDaoTests(PostgresServer server)
{
    private const string CertificateId = "00000000-0000-4000-8000-000000000021";
    private const string OtherId = "00000000-0000-4000-8000-000000000022";

    [Fact]
    public async Task Keeps_the_sni_list_with_the_certificate()
    {
        var daos = await CreateAsync(server);
        var certificates = daos.Get<CertificateDao>(CertificateDao.EntityName);

        var created = await certificates.InsertAsync(Certificate(CertificateId, "b.test", "a.test"), Nulls, Token);
        var updated = await certificates.UpdateAsync(Key(CertificateId), new JsonObject { ["snis"] = new JsonArray("c.test", "a.test") }, Nulls, Token);
        var read = await certificates.SelectWithNameListAsync(Key(CertificateId), Nulls, Token);
        var page = await certificates.PageAsync(null, null, Nulls, Token);

        Assert.Equal("""["a.test","b.test"]""", created.Value!["snis"]!.ToJsonString());
        Assert.Equal("""["a.test","c.test"]""", updated.Value!["snis"]!.ToJsonString());
        Assert.Equal("""["a.test","c.test"]""", read.Value!["snis"]!.ToJsonString());
        Assert.Equal("""["a.test","c.test"]""", Assert.Single(page.Value!.Entities)["snis"]!.ToJsonString());
        Assert.Null((await daos["snis"].SelectByFieldAsync("name", "b.test", Nulls, Token)).Value);
    }

    [Fact]
    public async Task Rejects_duplicated_and_taken_names()
    {
        var daos = await CreateAsync(server);
        var certificates = daos.Get<CertificateDao>(CertificateDao.EntityName);
        await certificates.InsertAsync(Certificate(CertificateId, "a.test"), Nulls, Token);

        var duplicated = await certificates.InsertAsync(Certificate(OtherId, "x.test", "x.test"), Nulls, Token);
        var taken = await certificates.InsertAsync(Certificate(OtherId, "a.test"), Nulls, Token);
        var missing = await certificates.SelectWithNameListAsync(Key(OtherId), Nulls, Token);

        Assert.Equal("schema violation (snis: x.test is duplicated)", duplicated.Error!.Message);
        Assert.Equal($"schema violation (snis: a.test already associated with existing certificate '{CertificateId}')", taken.Error!.Message);
        Assert.Equal(DaoErrorCode.NotFound, missing.Error!.Code);
    }

    [Fact]
    public async Task Deleting_a_certificate_removes_its_names()
    {
        var daos = await CreateAsync(server);
        var certificates = daos.Get<CertificateDao>(CertificateDao.EntityName);
        await certificates.InsertAsync(Certificate(CertificateId, "a.test", "b.test"), Nulls, Token);

        var deleted = await certificates.DeleteAsync(Key(CertificateId), Nulls, Token);

        Assert.True(deleted.Value);
        Assert.Empty((await daos["snis"].PageAsync(null, null, Nulls, Token)).Value!.Entities);
    }

    private static JsonObject Certificate(string id, params string[] snis) => new()
    {
        ["id"] = id,
        ["cert"] = TestCertificates.Certificate,
        ["key"] = TestCertificates.Key,
        ["snis"] = new JsonArray([.. snis.Select(static name => (JsonNode?)JsonValue.Create(name))]),
    };
}
