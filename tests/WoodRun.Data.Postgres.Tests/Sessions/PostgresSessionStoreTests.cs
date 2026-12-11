using WoodRun.Core.Sessions;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Data.Postgres.Sessions;

namespace WoodRun.Data.Postgres.Tests.Sessions;

public sealed class PostgresSessionStoreTests(PostgresServer server)
{
    private const string SessionId = "WSU8i_4TTWMhK03r4MbPS2pM6DPfubzi98hqX_pgKMo";
    private const string Data = """["payload"]""";
    private const long Now = 1796889600;

    [Fact(DisplayName = "database adapter stores consumer")]
    public async Task Stores_a_session_and_finds_it_by_session_id()
    {
        await using var connector = await ConnectAsync();
        var store = new PostgresSessionStore(connector);

        var inserted = await store.InsertAsync(SessionId, Data, Now + 3600, 3600, Token);
        var found = await store.FindAsync(SessionId, Token);

        Assert.Equal(inserted, found);
        Assert.Null(await store.FindAsync("missing", Token));
    }

    [Fact(DisplayName = "renews cookie")]
    public async Task Retired_sessions_stay_readable_until_the_stale_ttl_runs_out()
    {
        await using var connector = await ConnectAsync();
        var store = new PostgresSessionStore(connector);
        var old = await store.InsertAsync(SessionId, Data, Now + 4, 4, Token);

        await store.ExpireAsync(old.Id, Now + 10, 10, Token);
        Assert.Equal(Now + 10, (await store.FindAsync(SessionId, Token))?.Expires);

        await store.ExpireAsync(old.Id, Now - 1, -1, Token);
        Assert.Null(await store.FindAsync(SessionId, Token));
    }

    [Fact(DisplayName = "destroys session on logout")]
    public async Task Deleting_a_session_removes_it_and_its_metadata()
    {
        await using var connector = await ConnectAsync();
        var store = new PostgresSessionStore(connector);
        var inserted = await store.InsertAsync(SessionId, Data, Now + 3600, 3600, Token);
        await store.InsertMetadataAsync(new SessionMetadata(inserted.Id, SessionId, "ZGVmYXVsdA", "Y29vcA"), Token);

        await store.DeleteAsync(inserted.Id, Token);

        Assert.Null(await store.FindAsync(SessionId, Token));
        Assert.Empty(await store.FindMetadataAsync("ZGVmYXVsdA", "Y29vcA", Token));
    }

    [Fact(DisplayName = "store metadata")]
    public async Task Finds_metadata_by_audience_and_subject()
    {
        await using var connector = await ConnectAsync();
        var store = new PostgresSessionStore(connector);
        var inserted = await store.InsertAsync(SessionId, Data, Now + 3600, 3600, Token);
        var metadata = new SessionMetadata(inserted.Id, SessionId, "ZGVmYXVsdA", "Y29vcA");

        await store.InsertMetadataAsync(metadata, Token);

        Assert.Equal(metadata, Assert.Single(await store.FindMetadataAsync("ZGVmYXVsdA", "Y29vcA", Token)));
        Assert.Empty(await store.FindMetadataAsync("ZGVmYXVsdA", "other", Token));
    }

    [Fact]
    public async Task Rejects_metadata_for_an_unknown_session()
    {
        await using var connector = await ConnectAsync();
        var store = new PostgresSessionStore(connector);

        await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            store.InsertMetadataAsync(new SessionMetadata(Guid.NewGuid().ToString(), SessionId, "ZGVmYXVsdA", "Y29vcA"), Token));
    }

    private async Task<PostgresConnector> ConnectAsync()
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        return connector;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
