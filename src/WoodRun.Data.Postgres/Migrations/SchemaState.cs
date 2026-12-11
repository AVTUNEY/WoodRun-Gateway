namespace WoodRun.Data.Postgres.Migrations;

public sealed record SchemaState
{
    public bool NeedsBootstrap { get; init; }

    public IReadOnlyList<MigrationSubsystem>? ExecutedMigrations { get; init; }

    public IReadOnlyList<MigrationSubsystem>? PendingMigrations { get; init; }

    public IReadOnlyList<MigrationSubsystem>? MissingMigrations { get; init; }

    public IReadOnlyList<MigrationSubsystem>? NewMigrations { get; init; }

    public bool IsUpToDate => !NeedsBootstrap && NewMigrations is null;

    public static SchemaState From(IReadOnlyList<MigrationSubsystem> catalog, IReadOnlyList<SchemaMetaRow>? rows)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var byName = (rows ?? []).ToDictionary(static row => row.Subsystem, StringComparer.Ordinal);
        var executed = new List<MigrationSubsystem>();
        var pending = new List<MigrationSubsystem>();
        var missing = new List<MigrationSubsystem>();
        var fresh = new List<MigrationSubsystem>();
        foreach (var subsystem in catalog)
        {
            var split = Classify(subsystem, byName.GetValueOrDefault(subsystem.Name));
            Add(executed, subsystem, split.Executed);
            Add(pending, subsystem, split.Pending);
            Add(missing, subsystem, split.Missing);
            Add(fresh, subsystem, split.New);
        }

        return new SchemaState
        {
            NeedsBootstrap = rows is null,
            ExecutedMigrations = OrNull(executed),
            PendingMigrations = OrNull(pending),
            MissingMigrations = OrNull(missing),
            NewMigrations = OrNull(fresh),
        };
    }

    public static string Describe(IReadOnlyList<MigrationSubsystem> subsystems)
    {
        ArgumentNullException.ThrowIfNull(subsystems);
        var width = subsystems.Max(static subsystem => subsystem.Name.Length);
        return string.Join("\n", subsystems.Select(subsystem =>
            string.Concat(subsystem.Name.PadLeft(width), ": ", string.Join(", ", subsystem.Migrations.Select(static step => step.Name)))));
    }

    private static SubsystemSplit Classify(MigrationSubsystem subsystem, SchemaMetaRow? row)
    {
        var split = new SubsystemSplit();
        if (row is null)
        {
            split.New.AddRange(subsystem.Migrations);
            return split;
        }

        int? next = null;
        for (var index = 0; index < subsystem.Migrations.Count; index++)
        {
            var step = subsystem.Migrations[index];
            if (step.Name == row.LastExecuted)
            {
                next = index + 1;
            }

            var target = row.Executed.Contains(step.Name) ? split.Executed
                : row.Pending.Contains(step.Name) ? split.Pending
                : next is null || index >= next ? split.New
                : split.Missing;
            target.Add(step);
        }

        return split;
    }

    private static void Add(List<MigrationSubsystem> target, MigrationSubsystem subsystem, List<MigrationStep> steps)
    {
        if (steps.Count > 0)
        {
            target.Add(subsystem with { Migrations = steps });
        }
    }

    private static List<MigrationSubsystem>? OrNull(List<MigrationSubsystem> list) => list.Count > 0 ? list : null;

    private sealed class SubsystemSplit
    {
        public List<MigrationStep> Executed { get; } = [];

        public List<MigrationStep> Pending { get; } = [];

        public List<MigrationStep> Missing { get; } = [];

        public List<MigrationStep> New { get; } = [];
    }
}
