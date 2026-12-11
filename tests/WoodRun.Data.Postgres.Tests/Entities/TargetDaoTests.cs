using WoodRun.Data.Postgres.Entities;
using WoodRun.Schema.Errors;
using static WoodRun.Data.Postgres.Tests.Entities.EntityDaoTestBed;

namespace WoodRun.Data.Postgres.Tests.Entities;

public sealed class TargetDaoTests(PostgresServer server)
{
    private const string UpstreamId = "00000000-0000-4000-8000-000000000001";

    [Fact]
    public async Task Formats_targets_with_the_default_port()
    {
        var daos = await CreateAsync(server);
        await daos["upstreams"].InsertAsync(Json($$$"""{"id":"{{{UpstreamId}}}","name":"pool"}"""), Nulls, Token);

        var hostname = await daos["targets"].InsertAsync(Json($$$"""{"target":"a.test","upstream":{"id":"{{{UpstreamId}}}"}}"""), Nulls, Token);
        var ipv6 = await daos["targets"].InsertAsync(Json($$$"""{"target":"[::1]:81","upstream":{"id":"{{{UpstreamId}}}"}}"""), Nulls, Token);
        var invalid = await daos["targets"].InsertAsync(Json($$$"""{"target":"bad host!","upstream":{"id":"{{{UpstreamId}}}"}}"""), Nulls, Token);

        Assert.Equal("a.test:8000", Text(hostname.Value!["target"]));
        Assert.Equal("[0000:0000:0000:0000:0000:0000:0000:0001]:81", Text(ipv6.Value!["target"]));
        Assert.Equal(DaoErrorCode.SchemaViolation, invalid.Error!.Code);
        Assert.Equal("schema violation (target: Invalid target; not a valid hostname or ip address)", invalid.Error.Message);
    }

    [Fact]
    public async Task Pages_targets_newest_first_with_numeric_offsets()
    {
        var daos = await CreateAsync(server);
        await daos["upstreams"].InsertAsync(Json($$$"""{"id":"{{{UpstreamId}}}","name":"pool"}"""), Nulls, Token);
        foreach (var (id, target) in new[] { ("00000000-0000-4000-8000-000000000011", "a.test"), ("00000000-0000-4000-8000-000000000012", "b.test"), ("00000000-0000-4000-8000-000000000013", "c.test:81") })
        {
            await daos["targets"].InsertAsync(Json($$$"""{"id":"{{{id}}}","target":"{{{target}}}","upstream":{"id":"{{{UpstreamId}}}"}}"""), Nulls, Token);
        }

        var targets = daos.Get<TargetDao>(TargetDao.EntityName);
        var first = await targets.PageForUpstreamAsync(Key(UpstreamId), 2, null, Nulls, Token);
        var second = await targets.PageForUpstreamAsync(Key(UpstreamId), 2, first.Value!.Offset, Nulls, Token);
        var byAddress = await targets.SelectByUpstreamFilterAsync(Key(UpstreamId), null, "a.test:8000", Nulls, Token);
        var unformatted = await targets.SelectByUpstreamFilterAsync(Key(UpstreamId), null, "a.test", Nulls, Token);

        Assert.Equal(["c.test:81", "b.test:8000"], first.Value.Entities.Select(static target => Text(target["target"])));
        Assert.Equal("2", first.Value.Offset);
        Assert.Equal("a.test:8000", Text(Assert.Single(second.Value!.Entities)["target"]));
        Assert.Null(second.Value.Offset);
        Assert.Equal("00000000-0000-4000-8000-000000000011", Text(byAddress.Value!["id"]));
        Assert.Null(unformatted.Value);
    }
}
