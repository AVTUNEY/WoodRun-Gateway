using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Npgsql;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Strategy;

internal static partial class StrategyErrors
{
    private const string UniqueViolation = "23505";
    private const string NotNullViolation = "23502";
    private const string ForeignKeyViolation = "23503";
    private const string WorkspaceForeignKeySuffix = "_ws_id_fkey";
    private const string MissingReference = "is not present in table";

    public static string Text(PostgresException exception)
    {
        var message = string.Concat(exception.Severity, ": ", exception.MessageText);
        if (exception.Position > 0)
        {
            message = string.Concat(message, " (", exception.Position.ToString(CultureInfo.InvariantCulture), ")");
        }

        return exception.Detail is { } detail ? string.Concat(message, "\n", detail) : message;
    }

    public static DaoError Map(TableLayout layout, PostgresException exception, JsonObject? primaryKey, JsonObject? entity)
    {
        var text = Text(exception);
        return exception.SqlState switch
        {
            UniqueViolation => Unique(layout, text, primaryKey, entity),
            NotNullViolation => DaoError.PrimaryKeyViolation(primaryKey ?? PrimaryKeyOf(layout, entity)),
            ForeignKeyViolation when exception.ConstraintName?.EndsWith(WorkspaceForeignKeySuffix, StringComparison.Ordinal) == true => Workspace(layout, text),
            ForeignKeyViolation when text.Contains(MissingReference, StringComparison.Ordinal) => MissingForeign(layout, text, primaryKey, entity),
            ForeignKeyViolation => DaoError.ForeignKeyRestricted(layout.Schema.Name ?? "", ReferencingTable(text)),
            _ => DaoError.DatabaseError(text),
        };
    }

    private static DaoError Unique(TableLayout layout, string text, JsonObject? primaryKey, JsonObject? entity)
    {
        var schema = layout.Schema;
        if (text.Contains(TableLayout.CacheKeyColumn, StringComparison.Ordinal) && schema.Definition.CacheKey is { } cacheKey)
        {
            var keys = new JsonObject();
            foreach (var name in cacheKey)
            {
                var value = entity?[name];
                keys[name] = schema.FieldsByName[name].Type == FieldType.Foreign && value is JsonObject reference
                    ? schema.Registry.Get(schema.FieldsByName[name].Reference!)!.ExtractPrimaryKeyValues(reference)
                    : value?.DeepClone();
            }

            return DaoError.UniqueViolation(keys);
        }

        foreach (var field in schema.Fields.Where(static field => field.Unique))
        {
            if (text.Contains(field.Name, StringComparison.Ordinal))
            {
                return DaoError.UniqueViolation(new JsonObject { [field.Name] = entity?[field.Name]?.DeepClone() });
            }
        }

        return DaoError.PrimaryKeyViolation(primaryKey ?? PrimaryKeyOf(layout, entity));
    }

    private static DaoError Workspace(TableLayout layout, string text)
    {
        if (layout.Schema.Name == "workspaces")
        {
            return DaoError.ForeignKeyRestricted(layout.Schema.Name, ReferencingTable(text));
        }

        var match = WorkspaceValue().Match(text);
        return DaoError.InvalidWorkspace(match.Success ? match.Groups[1].Value : "null");
    }

    private static DaoError MissingForeign(TableLayout layout, string text, JsonObject? primaryKey, JsonObject? entity)
    {
        foreach (var field in layout.Schema.Fields.Where(static field => field.Type == FieldType.Foreign))
        {
            if (layout.Schema.Registry.Get(field.Reference ?? "") is not { } foreign || !text.Contains(SqlText.Identifier(foreign.Name ?? ""), StringComparison.Ordinal))
            {
                continue;
            }

            var foreignKey = new JsonObject();
            foreach (var key in foreign.PrimaryKey)
            {
                foreignKey[key] = (entity?[field.Name] as JsonObject)?[key]?.DeepClone()
                    ?? primaryKey?[key]?.DeepClone()
                    ?? (primaryKey?[field.Name] as JsonObject)?[key]?.DeepClone();
            }

            return DaoError.ForeignKeyInvalidReference(foreignKey, field.Name, foreign.Name ?? "");
        }

        return DaoError.DatabaseError(text);
    }

    private static string ReferencingTable(string text)
    {
        var match = ReferencedFrom().Match(text);
        return match.Success ? match.Groups[1].Value : "";
    }

    private static JsonObject PrimaryKeyOf(TableLayout layout, JsonObject? entity)
    {
        var key = new JsonObject();
        foreach (var name in layout.Schema.PrimaryKey)
        {
            key[name] = entity?[name]?.DeepClone();
        }

        return key;
    }

    [GeneratedRegex("ws_id\\)=\\(([^)]*)\\)")]
    private static partial Regex WorkspaceValue();

    [GeneratedRegex("is still referenced from table \"(.*)\"\\.")]
    private static partial Regex ReferencedFrom();
}
