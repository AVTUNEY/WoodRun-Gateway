using System.Text.Json.Nodes;
using WoodRun.Schema.Engine;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.EntityChecks;

public sealed record DistinctCheck(IReadOnlyList<string> Fields) : EntityCheck
{
    internal override string CheckName => "distinct";

    internal override bool CheckerRunsWithMissingFields => false;

    internal override bool CheckerRunsWithInvalidFields => true;

    internal override IReadOnlyList<CheckedField> CheckedFields() => CheckedField.AllRequired(Fields);

    internal override EntityCheckOutcome Evaluate(EntityCheckContext context)
    {
        var seen = new List<JsonNode?>();
        foreach (var name in Fields)
        {
            var value = context.Get(name);
            if (!LuaValues.IsNonEmpty(value))
            {
                continue;
            }

            if (seen.Any(previous => LuaValues.RawEquals(previous, value.Node)))
            {
                return EntityCheckOutcome.Fail(LuaFormat.QuotedList(Fields));
            }

            seen.Add(value.Node);
        }

        return EntityCheckOutcome.Ok;
    }

    internal override string? MessageTemplate(ValidationRun run) => ValidationMessages.Distinct;
}
