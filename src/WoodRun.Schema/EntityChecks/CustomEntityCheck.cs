using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.EntityChecks;

public sealed record CustomEntityCheck(IReadOnlyList<string> FieldSources, Func<JsonObject, CheckResult> Fn) : EntityCheck
{
    internal override string CheckName => "custom_entity_check";

    internal override bool CheckerRunsWithMissingFields => false;

    internal override bool CheckerRunsWithInvalidFields => false;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.AllRequired(FieldSources);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context)
    {
        var result = Fn(context.Projection);
        return result.IsValid ? EntityCheckOutcome.Ok : EntityCheckOutcome.Fail(result.Message);
    }

    internal override string Describe()
    {
        var sources = string.Join(", ", FieldSources.Select(static source => "\"" + source + "\""));
        return "{ " + CheckName + " = { field_sources = { " + sources + " } } }";
    }
}
