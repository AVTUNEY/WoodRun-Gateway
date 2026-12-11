using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record OnlyOneOfCheck(IReadOnlyList<string> Fields) : EntityCheck
{
    internal override string CheckName => "only_one_of";

    internal override bool CheckerRunsWithMissingFields => false;

    internal override bool CheckerRunsWithInvalidFields => true;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.AllRequired(Fields);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context) =>
        Fields.Count(context.IsNonEmpty) == 1 ? EntityCheckOutcome.Ok : EntityCheckOutcome.Fail(LuaFormat.QuotedList(Fields));

    internal override string? MessageTemplate(ValidationRun run) => ValidationMessages.OnlyOneOf;
}
