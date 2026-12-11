using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record MutuallyExclusiveSetsCheck(IReadOnlyList<string> Set1, IReadOnlyList<string> Set2) : EntityCheck
{
    internal override string CheckName => "mutually_exclusive_sets";

    internal override bool CheckerRunsWithMissingFields => true;

    internal override bool CheckerRunsWithInvalidFields => false;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.NoneRequired(Set1.Concat(Set2));

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context)
    {
        var first = context.NonEmpty(Set1);
        var second = context.NonEmpty(Set2);
        return first.Count > 0 && second.Count > 0
            ? EntityCheckOutcome.Fail(LuaFormat.QuotedGroups([first, second]))
            : EntityCheckOutcome.Ok;
    }

    internal override string? MessageTemplate(ValidationRun run) => ValidationMessages.MutuallyExclusiveSets;
}
