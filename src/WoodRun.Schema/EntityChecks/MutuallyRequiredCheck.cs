using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema.EntityChecks;

public sealed record MutuallyRequiredCheck(IReadOnlyList<string> Fields) : EntityCheck
{
    internal override string CheckName => "mutually_required";

    internal override bool CheckerRunsWithMissingFields => true;

    internal override bool CheckerRunsWithInvalidFields => false;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.AllRequired(Fields);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context) =>
        FieldGroups.MutuallyRequired(context.Projection, Fields) is { } error
            ? EntityCheckOutcome.Fail(error)
            : EntityCheckOutcome.Ok;

    internal override string? MessageTemplate(ValidationRun run) => ValidationMessages.MutuallyRequired;
}
