using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class EntityCheckRunner
{
    public static void RunAll(SchemaScope scope, IEnumerable<EntityCheck> checks, JsonObject input, bool fullCheck, ErrorTree errors)
    {
        foreach (var check in checks)
        {
            Run(scope, check, input, fullCheck, errors);
        }
    }

    private static void Run(SchemaScope scope, EntityCheck check, JsonObject input, bool fullCheck, ErrorTree errors)
    {
        var projection = Project(scope, check, input, errors);
        if (projection is null)
        {
            return;
        }

        if (projection.HasInvalidFields && !check.CheckerRunsWithInvalidFields && !check.RunWithInvalidFields)
        {
            return;
        }

        if (projection.AllAbsent && !(check.CheckerRunsWithMissingFields && fullCheck))
        {
            return;
        }

        if (projection.Missing.Count > 0)
        {
            var message = new ErrorMessage(scope.Run.RequiredForEntityCheck);
            projection.Missing.ForEach(name => FieldPath.SetError(errors, name, message));
            return;
        }

        var outcome = check.Evaluate(new EntityCheckContext(projection.Values, errors, scope, scope.Run));
        if (!outcome.IsValid)
        {
            errors.AddEntityError(outcome.CustomError ?? Describe(check, outcome, scope.Run));
        }
    }

    private static string Describe(EntityCheck check, EntityCheckOutcome outcome, ValidationRun run)
    {
        var template = check.MessageTemplate(run);
        var message = template is null ? outcome.Detail : LuaFormat.Format(template, outcome.Detail);
        return message ?? LuaFormat.Format(ValidationMessages.EntityCheck, check.CheckName, check.Describe());
    }

    private static CheckProjection? Project(SchemaScope scope, EntityCheck check, JsonObject input, ErrorTree errors)
    {
        var projection = new CheckProjection();
        foreach (var checkedField in check.CheckedFields())
        {
            var name = checkedField.Name;
            var value = FieldPath.Get(input, name);
            var field = scope.FindField(name);
            if (!value.IsPresent)
            {
                projection.AddAbsent(name, IsDemanded(check, checkedField, field));
            }
            else if (IsVaultReference(field, value))
            {
                return null;
            }

            projection.Add(name, value, errors.ContainsKey(name));
        }

        return projection;
    }

    private static bool IsDemanded(EntityCheck check, CheckedField checkedField, FieldDefinition? field) =>
        !check.CheckerRunsWithMissingFields && !check.RunWithMissingFields && checkedField.IsRequired && field?.Nilable != true;

    private static bool IsVaultReference(FieldDefinition? field, FieldValue value) =>
        field is { Type: FieldType.String, Referenceable: true } && VaultReferences.IsReference(value.Node);
}
