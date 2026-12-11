using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Entities;
using WoodRun.Schema.Errors;
using static WoodRun.Data.Postgres.Tests.Entities.EntityDaoTestBed;

namespace WoodRun.Data.Postgres.Tests.Entities;

public sealed class CatalogDaoTests(PostgresServer server)
{
    private const string ServiceId = "00000000-0000-4000-8000-000000000031";
    private const string RouteId = "00000000-0000-4000-8000-000000000032";

    [Fact]
    public async Task Tags_are_paged_by_entity_and_ordinality_and_are_read_only()
    {
        var daos = await CreateAsync(server);
        await daos["services"].InsertAsync(Json($$$"""{"id":"{{{ServiceId}}}","host":"a.test","tags":["blue","green"]}"""), Nulls, Token);
        await daos["routes"].InsertAsync(Json($$$"""{"id":"{{{RouteId}}}","paths":["/r"],"tags":["blue"]}"""), Nulls, Token);
        var tags = daos.Get<TagDao>(TagDao.EntityName);

        var first = await tags.PageAsync(2, null, Nulls, Token);
        var second = await tags.PageAsync(2, first.Value!.Offset, Nulls, Token);
        var blue = await tags.PageByTagAsync("blue", null, null, Nulls, Token);
        var invalid = await tags.PageByTagAsync("a,b", null, null, Nulls, Token);
        var write = await tags.InsertAsync(Json("""{"tag":"x"}"""), Nulls, Token);

        Assert.Equal(["blue", "green"], first.Value.Entities.Select(static tag => Text(tag["tag"])));
        Assert.Equal("WyIwMDAwMDAwMC0wMDAwLTQwMDAtODAwMC0wMDAwMDAwMDAwMzEiLDJd", first.Value.Offset);
        Assert.Equal("routes", Text(Assert.Single(second.Value!.Entities)["entity_name"]));
        Assert.Equal([ServiceId, RouteId], blue.Value!.Entities.Select(static tag => Text(tag["entity_id"])));
        Assert.Equal(DaoErrorCode.InvalidUnique, invalid.Error!.Code);
        Assert.Equal("schema violation (tags: does not support insert/upsert/update/delete operations)", write.Error!.Message);
    }

    [Fact]
    public async Task Plugin_protocols_must_match_the_route()
    {
        var daos = await CreateAsync(server);
        await daos["routes"].InsertAsync(Json($$$"""{"id":"{{{RouteId}}}","paths":["/g"],"protocols":["grpc"]}"""), Nulls, Token);

        var mismatch = await daos["plugins"].InsertAsync(Json($$$"""{"name":"key-auth","protocols":["http"],"route":{"id":"{{{RouteId}}}"}}"""), Nulls, Token);

        Assert.Equal("schema violation (protocols: must match the associated route's protocols)", mismatch.Error!.Message);
    }

    [Fact]
    public async Task Referenced_ca_certificates_cannot_be_deleted()
    {
        var daos = await CreateAsync(server);
        var ca = await daos["ca_certificates"].InsertAsync(new JsonObject { ["cert"] = TestCertificates.Certificate }, Nulls, Token);
        var caId = Text(ca.Value!["id"]);
        var service = await daos["services"].InsertAsync(Json($$$"""{"id":"{{{ServiceId}}}","host":"a.test","protocol":"https","ca_certificates":["{{{caId}}}"]}"""), Nulls, Token);

        Assert.Null(service.Error);
        var refused = await daos["ca_certificates"].DeleteAsync(Key(caId), Nulls, Token);

        Assert.Equal(DaoErrorCode.ReferencedByOthers, refused.Error!.Code);
        Assert.Equal($"ca certificate {caId} is still referenced by services (id = {ServiceId})", refused.Error.Message);
    }

    [Fact]
    public async Task Key_cache_keys_use_the_key_id_and_set()
    {
        var daos = await CreateAsync(server);
        var schema = daos["keys"].Schema;

        Assert.Equal("keys:kid-1:set-1", CacheKeys.For(schema, Json("""{"kid":"kid-1","set":{"id":"set-1"}}"""), "ws"));
        Assert.Equal("keys:nil:", CacheKeys.For(schema, Json("""{"name":"k"}"""), "ws"));
    }
}
