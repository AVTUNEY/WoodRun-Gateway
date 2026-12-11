using WoodRun.Data.Postgres.Migrations;

namespace WoodRun.Data.Postgres.Tests.Migrations;

public sealed class SchemaStateTests
{
    private static readonly IReadOnlyList<MigrationSubsystem> _catalog =
    [
        new("core", [new("000_base", false), new("001_next", true), new("002_last", false)]),
        new("acl", [new("000_base_acl", false)]),
    ];

    [Fact]
    public void No_schema_meta_needs_bootstrap()
    {
        var state = SchemaState.From(_catalog, null);

        Assert.True(state.NeedsBootstrap);
        Assert.Equal(["core", "acl"], state.NewMigrations!.Select(static subsystem => subsystem.Name));
        Assert.False(state.IsUpToDate);
    }

    [Fact]
    public void Splits_executed_pending_and_new_migrations()
    {
        var state = SchemaState.From(_catalog, [new SchemaMetaRow("core", "001_next", ["000_base"], ["001_next"])]);

        Assert.Equal(["000_base"], Names(state.ExecutedMigrations!));
        Assert.Equal(["001_next"], Names(state.PendingMigrations!));
        Assert.Equal(["002_last", "000_base_acl"], Names(state.NewMigrations!));
        Assert.Null(state.MissingMigrations);
    }

    [Fact]
    public void A_gap_before_the_last_executed_migration_is_missing()
    {
        var state = SchemaState.From(_catalog, [new SchemaMetaRow("core", "002_last", ["001_next", "002_last"], []), new SchemaMetaRow("acl", "000_base_acl", ["000_base_acl"], [])]);

        Assert.Null(state.MissingMigrations);
        Assert.Equal(["000_base"], Names(state.NewMigrations!));
    }

    [Fact]
    public void Describe_right_aligns_subsystem_names()
    {
        var text = SchemaState.Describe(_catalog);

        Assert.Equal("core: 000_base, 001_next, 002_last\n acl: 000_base_acl", text);
    }

    [Fact]
    public void Catalog_has_every_bundled_subsystem_with_migrations()
    {
        Assert.Equal(69, MigrationCatalog.All.Sum(static subsystem => subsystem.Migrations.Count));
        Assert.Equal("core", MigrationCatalog.All[0].Name);
        Assert.Equal(["core", "key-auth"], MigrationCatalog.For(new HashSet<string> { "key-auth", "cors" }).Select(static subsystem => subsystem.Name));
    }

    private static IEnumerable<string> Names(IReadOnlyList<MigrationSubsystem> subsystems) =>
        subsystems.SelectMany(static subsystem => subsystem.Migrations).Select(static step => step.Name);
}
