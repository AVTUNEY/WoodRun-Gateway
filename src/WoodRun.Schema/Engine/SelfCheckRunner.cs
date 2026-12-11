using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Engine;

internal static class SelfCheckRunner
{
    public static void Run(EntitySchema schema, Func<JsonObject, CheckResult> check, JsonObject input, ErrorTree errors, ValidationRun run)
    {
        var missing = schema.EachField()
            .Where(field => !input.ContainsKey(field.Name) && !field.Nilable)
            .ToList();
        missing.ForEach(field => errors.Set(field.Name, run.RequiredForEntityCheck));
        if (missing.Count > 0)
        {
            return;
        }

        var result = check(input);
        if (result.IsValid)
        {
            return;
        }

        if (result.Message is not null)
        {
            errors.AddEntityError(result.Message);
        }
        else if (result.Errors is not null)
        {
            Merge(result.Errors, errors);
        }
        else
        {
            errors.AddEntityError(ValidationMessages.Check);
        }
    }

    private static void Merge(ErrorTree checkErrors, ErrorTree errors)
    {
        foreach (var entry in checkErrors.Entries.Where(static entry => entry.Key.IsIndex).OrderBy(static entry => entry.Key.Index))
        {
            errors.AddEntityError(entry.Value);
        }

        foreach (var entry in checkErrors.Entries.Where(static entry => !entry.Key.IsIndex))
        {
            errors.Set(entry.Key, entry.Value);
        }
    }
}
