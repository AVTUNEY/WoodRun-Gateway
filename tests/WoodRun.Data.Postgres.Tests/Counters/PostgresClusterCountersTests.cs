using WoodRun.Core.Counters;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Counters;
using WoodRun.Data.Postgres.Migrations;

namespace WoodRun.Data.Postgres.Tests.Counters;

public sealed class PostgresClusterCountersTests(PostgresServer server)
{
    private const string Empty = "00000000-0000-0000-0000-000000000000";
    private const string RouteId = "00000000-0000-4000-8000-000000000001";

    [Fact]
    public async Task Increments_every_period_and_reads_each_counter()
    {
        await using var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var counters = new PostgresClusterCounters(connector);
        var hour = new ClusterCounterKey("client-a", "hour", 1796889600, Empty, RouteId, 3600);
        var day = new ClusterCounterKey("client-a", "day", 1796860800, Empty, RouteId, 86400);

        await counters.IncrementAsync([hour, day], 1, Token);
        await counters.IncrementAsync([hour, day], 1, Token);

        Assert.Equal(2, await counters.UsageAsync(hour, Token));
        Assert.Equal(2, await counters.UsageAsync(day, Token));
        Assert.Equal(0, await counters.UsageAsync(hour with { Identifier = "client-b" }, Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
