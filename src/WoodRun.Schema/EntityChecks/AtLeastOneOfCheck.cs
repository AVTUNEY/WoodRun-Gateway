using WoodRun.Schema.Engine;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record AtLeastOneOfCheck(IReadOnlyList<string> Fields) : EntityCheck
{
    internal override string CheckName => "at_least_one_of";

    internal override bool CheckerRunsWithMissingFields => true;

    internal override bool CheckerRunsWithInvalidFields => true;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.AllRequired(Fields);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context) =>
        Fields.Any(context.IsNonEmpty) ? EntityCheckOutcome.Ok : EntityCheckOutcome.Fail(LuaFormat.QuotedList(Fields));

    internal override string? MessageTemplate(ValidationRun run) => run.AtLeastOneOf;
}
