using WoodRun.Schema.Engine;

namespace WoodRun.Schema.EntityChecks;

public abstract record EntityCheck
{
    private protected EntityCheck()
    {
    }

    public bool RunWithMissingFields { get; init; }

    public bool RunWithInvalidFields { get; init; }

    internal abstract string CheckName { get; }

    internal abstract bool CheckerRunsWithMissingFields { get; }

    internal abstract bool CheckerRunsWithInvalidFields { get; }

    internal abstract IReadOnlyList<CheckedField> CheckedFields();

    internal abstract EntityCheckOutcome Evaluate(EntityCheckContext context);

    internal virtual string? MessageTemplate(ValidationRun run) => null;

    internal virtual string Describe() => CheckName;
}
