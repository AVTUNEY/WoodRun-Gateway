using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Events;
using WoodRun.Data.Postgres.Migrations;

namespace WoodRun.Data.Postgres.Tests.Sync;

public sealed class ClusterEventsTests(PostgresServer server)
{
    private const string NodeA = "00000000-0000-4000-8000-00000000000a";
    private const string NodeB = "00000000-0000-4000-8000-00000000000b";

    [Fact]
    public async Task Other_nodes_receive_each_event_once_and_never_their_own()
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var nodeA = new ClusterEvents(connector, NodeA, new ClusterEventOptions());
        var nodeB = new ClusterEvents(connector, NodeB, new ClusterEventOptions());
        await nodeB.InitializeAsync(Token);

        await nodeA.BroadcastAsync(ChangeEvents.InvalidationsChannel, ChangeEvents.RouterVersion, Token);
        var first = await nodeB.PollAsync(Token);
        var again = await nodeB.PollAsync(Token);
        var own = await nodeA.PollAsync(Token);

        var received = Assert.Single(first);
        Assert.Equal((ChangeEvents.InvalidationsChannel, ChangeEvents.RouterVersion, NodeA), (received.Channel, received.Data, received.NodeId));
        Assert.Null(received.NotBefore);
        Assert.Empty(again);
        Assert.Empty(own);
    }

    [Fact]
    public async Task Delayed_events_carry_their_not_before_time()
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var nodeA = new ClusterEvents(connector, NodeA, new ClusterEventOptions { PollDelay = 3, PollOffset = 3 });
        var nodeB = new ClusterEvents(connector, NodeB, new ClusterEventOptions { PollOffset = 3 });
        await nodeB.InitializeAsync(Token);

        await nodeA.BroadcastAsync(ChangeEvents.TargetsChannel, "create:x", Token);
        var received = Assert.Single(await nodeB.PollAsync(Token));

        Assert.True(received.NotBefore > nodeB.ServerTime);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
