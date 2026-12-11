using Npgsql;

namespace WoodRun.Data.Postgres.Tests.Migrations;

public sealed class MigrationsCommandTests(PostgresServer server)
{
    private const int MigrationCount = 69;

    [Fact(DisplayName = "rejects invalid commands")]
    public async Task Rejects_invalid_commands()
    {
        var cli = await CliAsync();

        var (code, _, stderr) = await cli.RunAsync("invalid");

        Assert.Equal(1, code);
        Assert.Contains("No such command for migrations: invalid", stderr, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "reset cannot run non-interactively without --yes")]
    public async Task Reset_needs_yes()
    {
        var (code, _, stderr) = await (await CliAsync()).RunAsync("reset");

        Assert.Equal(1, code);
        Assert.Contains("not a tty", stderr, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "reset runs non-interactively with --yes, even if the database is in a bad state, and not twice")]
    public async Task Reset_with_yes()
    {
        var database = await server.CreateDatabaseAsync();
        var cli = new MigrationsCli(database);
        await cli.RunAsync("bootstrap");
        await ExecuteAsync(database, "DROP TABLE locks");

        Assert.Equal(0, (await cli.RunAsync("reset --yes")).Code);
        var (code, stdout, _) = await cli.RunAsync("reset --yes");
        Assert.Equal(1, code);
        Assert.Contains("nothing to reset", stdout, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "bootstrap runs once, and again only when forced")]
    public async Task Bootstrap_runs_and_bootstraps_the_database()
    {
        var cli = await CliAsync();

        var (code, stdout, _) = await cli.RunAsync("bootstrap");
        Assert.Equal(0, code);
        Assert.Contains("\nmigrating core", "\n" + stdout, StringComparison.Ordinal);
        Assert.Contains($"\n{MigrationCount} migrations processed\n", stdout, StringComparison.Ordinal);
        Assert.Contains("\nDatabase is up-to-date\n", stdout, StringComparison.Ordinal);

        var again = await cli.RunAsync("bootstrap");
        Assert.Equal(0, again.Code);
        Assert.Contains("Database already bootstrapped", again.Stdout, StringComparison.Ordinal);

        var forced = await cli.RunAsync("bootstrap --force");
        Assert.Equal(0, forced.Code);
        Assert.Contains($"\n{MigrationCount} migrations processed\n", forced.Stdout, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "list fails if not bootstrapped and lists migrations if bootstrapped")]
    public async Task List()
    {
        var database = await server.CreateDatabaseAsync();
        var cli = new MigrationsCli(database);

        var (code, stdout, _) = await cli.RunAsync("list");
        Assert.Equal(3, code);
        Assert.Contains("Database needs bootstrapping", stdout, StringComparison.Ordinal);

        await cli.RunAsync("bootstrap");
        Assert.Equal(0, (await cli.RunAsync("up")).Code);
        var listed = await cli.RunAsync("list");
        Assert.Equal(0, listed.Code);
        Assert.Contains("Executed migrations:", listed.Stdout, StringComparison.Ordinal);
        Assert.Equal(MigrationCount, await ScalarAsync(database, "SELECT SUM(array_length(executed, 1))::int FROM schema_meta"));
    }

    [Fact(DisplayName = "list shows new migrations of plugins enabled after bootstrap; up and finish apply them")]
    public async Task Lists_pending_migrations_if_any()
    {
        var database = await server.CreateDatabaseAsync();
        var cli = new MigrationsCli(database);
        await cli.RunAsync("bootstrap", plugins: "off");

        var (code, stdout, _) = await cli.RunAsync("list", plugins: "key-auth");
        Assert.Equal(5, code);
        Assert.Contains("New migrations available:\nkey-auth: 000_base_key_auth, 002_130_to_140, 003_200_to_210, 004_320_to_330\n\nRun 'woodrun migrations up' to proceed", stdout, StringComparison.Ordinal);

        var up = await cli.RunAsync("up", plugins: "key-auth");
        Assert.Equal(0, up.Code);
        Assert.Contains("key-auth migrated up to: 003_200_to_210 (pending)", up.Stdout, StringComparison.Ordinal);
        Assert.Contains("Database has pending migrations; run 'woodrun migrations finish' when ready", up.Stdout, StringComparison.Ordinal);
        Assert.Equal(4, (await cli.RunAsync("list", plugins: "key-auth")).Code);

        var finish = await cli.RunAsync("finish", plugins: "key-auth");
        Assert.Equal(0, finish.Code);
        Assert.Equal(0, (await cli.RunAsync("list", plugins: "key-auth")).Code);
        Assert.Equal(1, await ScalarAsync(database, "SELECT count(*)::int FROM information_schema.tables WHERE table_name = 'keyauth_credentials'"));
    }

    private async Task<MigrationsCli> CliAsync() => new(await server.CreateDatabaseAsync());

    private static async Task ExecuteAsync(Connection.PostgresOptions database, string sql)
    {
        await using var connection = new NpgsqlConnection(Connection(database));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<int> ScalarAsync(Connection.PostgresOptions database, string sql)
    {
        await using var connection = new NpgsqlConnection(Connection(database));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (int)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private static string Connection(Connection.PostgresOptions database) => new NpgsqlConnectionStringBuilder
    {
        Host = database.Host,
        Port = database.Port,
        Database = database.Database,
        Username = database.User,
        Password = database.Password,
    }.ConnectionString;
}
