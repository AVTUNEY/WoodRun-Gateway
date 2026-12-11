using WoodRun.Schema.Definitions;
using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record ConditionalCheck : EntityCheck
{
    public required string IfField { get; init; }

    public required FieldDefinition IfMatch { get; init; }

    public required string ThenField { get; init; }

    public required FieldDefinition ThenMatch { get; init; }

    public string? ThenErr { get; init; }

    internal override string CheckName => "conditional";

    internal override bool CheckerRunsWithMissingFields => false;

    internal override bool CheckerRunsWithInvalidFields => true;

    internal override IReadOnlyList<CheckedField> CheckedFields() =>
        [new CheckedField(IfField, true), new CheckedField(ThenField, false)];

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context)
    {
        if (!context.Matches(IfField, IfMatch, context.Get(IfField)))
        {
            return EntityCheckOutcome.Ok;
        }

        var thenValue = context.Get(ThenField);
        if (ThenMatch.Required && thenValue.Node is null)
        {
            FieldPath.SetError(context.Errors, ThenField, new ErrorMessage(ValidationMessages.Required));
            return EntityCheckOutcome.Fail(IfField);
        }

        var error = context.Scope.ValidateField(context.Specialize(ThenField, ThenMatch), thenValue.Node);
        if (error is null)
        {
            return EntityCheckOutcome.Ok;
        }

        FieldPath.SetError(context.Errors, ThenField, error);
        return EntityCheckOutcome.Fail(IfField, ThenErr is null ? null : LuaFormat.Format(ThenErr, IfField));
    }

    internal override string? MessageTemplate(ValidationRun run) => ValidationMessages.Conditional;
}
