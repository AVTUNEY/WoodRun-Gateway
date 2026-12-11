using WoodRun.Schema.Definitions;
using WoodRun.Schema.Engine;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record ConditionalAtLeastOneOfCheck : EntityCheck
{
    public required string IfField { get; init; }

    public required FieldDefinition IfMatch { get; init; }

    public required IReadOnlyList<string> ThenAtLeastOneOf { get; init; }

    public string? ThenErr { get; init; }

    public FieldDefinition? ElseMatch { get; init; }

    public IReadOnlyList<string>? ElseThenAtLeastOneOf { get; init; }

    public string? ElseThenErr { get; init; }

    internal override string CheckName => "conditional_at_least_one_of";

    internal override bool CheckerRunsWithMissingFields => true;

    internal override bool CheckerRunsWithInvalidFields => true;

    internal override IReadOnlyList<CheckedField> CheckedFields() =>
        CheckedField.NoneRequired([IfField, .. ThenAtLeastOneOf, .. ElseThenAtLeastOneOf ?? []]);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context)
    {
        var ifValue = context.Get(IfField);
        if (!ifValue.IsPresent)
        {
            return EntityCheckOutcome.Ok;
        }

        if (context.Matches(IfField, IfMatch, ifValue))
        {
            return RequireOneOf(context, ThenAtLeastOneOf, ThenErr);
        }

        if (ElseMatch is null || !context.Matches(IfField, ElseMatch, ifValue))
        {
            return EntityCheckOutcome.Ok;
        }

        return RequireOneOf(context, ElseThenAtLeastOneOf ?? [], ElseThenErr);
    }

    internal override string? MessageTemplate(ValidationRun run) => run.ConditionalAtLeastOneOf;

    private static EntityCheckOutcome RequireOneOf(EntityCheckContext context, IReadOnlyList<string> names, string? customError)
    {
        if (names.Any(context.IsNonEmpty))
        {
            return EntityCheckOutcome.Ok;
        }

        var list = LuaFormat.QuotedList(names);
        return EntityCheckOutcome.Fail(list, customError is null ? null : LuaFormat.Format(customError, list));
    }
}
