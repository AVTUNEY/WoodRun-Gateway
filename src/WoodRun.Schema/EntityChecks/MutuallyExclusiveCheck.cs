using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record MutuallyExclusiveCheck(IReadOnlyList<string> Fields) : EntityCheck
{
    internal override string CheckName => "mutually_exclusive";

    internal override bool CheckerRunsWithMissingFields => true;

    internal override bool CheckerRunsWithInvalidFields => false;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.AllRequired(Fields);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context) =>
        context.NonEmpty(Fields).Count <= 1 ? EntityCheckOutcome.Ok : EntityCheckOutcome.Fail(LuaFormat.QuotedList(Fields));

    internal override string? MessageTemplate(ValidationRun run) => ValidationMessages.MutuallyExclusive;
}
