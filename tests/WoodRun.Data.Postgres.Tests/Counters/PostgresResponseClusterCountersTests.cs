using WoodRun.Core.Counters;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Counters;
using WoodRun.Data.Postgres.Migrations;

namespace WoodRun.Data.Postgres.Tests.Counters;

public sealed class PostgresResponseClusterCountersTests(PostgresServer server)
{
    private const string RouteId = "00000000-0000-4000-8000-000000000011";
    private const string ServiceId = "00000000-0000-4000-8000-000000000012";
    private const string Identifier = "00000000-0000-4000-8000-000000000013";
    private const long Timestamp = 1424217600;

    private static readonly (string Period, long Start)[] _periods =
    [
        ("second", Timestamp), ("minute", Timestamp), ("hour", Timestamp), ("day", Timestamp), ("month", 1422748800), ("year", 1420070400),
    ];

    [Fact(DisplayName = "Plugin: response-ratelimiting (policies) [#postgres] cluster should return 0 when ratelimiting metrics are not existing")]
    public async Task Returns_zero_without_metrics()
    {
        var counters = await CountersAsync();

        foreach (var key in Keys(Timestamp))
        {
            Assert.Equal(0, await counters.UsageAsync(key, Token));
        }
    }

    [Fact(DisplayName = "Plugin: response-ratelimiting (policies) [#postgres] cluster should increment ratelimiting metrics with the given period")]
    public async Task Increments_every_period()
    {
        var counters = await CountersAsync();

        await counters.IncrementAsync(Keys(Timestamp), 1, Token);
        foreach (var key in Keys(Timestamp))
        {
            Assert.Equal(1, await counters.UsageAsync(key, Token));
        }

        await counters.IncrementAsync(Keys(Timestamp), 1, Token);
        foreach (var key in Keys(Timestamp))
        {
            Assert.Equal(2, await counters.UsageAsync(key, Token));
        }

        var later = Keys(Timestamp + 1);
        await counters.IncrementAsync(later, 1, Token);
        foreach (var key in later)
        {
            Assert.Equal(key.Period == "video_second" ? 1 : 3, await counters.UsageAsync(key, Token));
        }
    }

    private static List<ClusterCounterKey> Keys(long now) =>
        [.. _periods.Select(period => new ClusterCounterKey(Identifier, "video_" + period.Period, period.Period == "second" ? now : period.Start, ServiceId, RouteId, 0))];

    private async Task<PostgresResponseClusterCounters> CountersAsync()
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        return new PostgresResponseClusterCounters(connector);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
