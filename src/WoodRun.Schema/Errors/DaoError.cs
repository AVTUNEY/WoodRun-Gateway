using System.Text.Json.Nodes;

namespace WoodRun.Schema.Errors;

public sealed record DaoError(DaoErrorCode Code, string Name, string Message, JsonNode? Fields = null, JsonNode? Options = null)
{
    private const string InvalidPrimaryKeyName = "invalid primary key";
    private const string SchemaViolationName = "schema violation";
    private const string NotFoundName = "not found";
    private const string InvalidOffsetName = "invalid offset";
    private const string InvalidSizeName = "invalid size";
    private const string InvalidUniqueName = "invalid unique ";
    private const string InvalidOptionsName = "invalid options";
    private const string OperationUnsupportedName = "operation unsupported";
    private const string ForeignKeysUnresolvedName = "foreign keys unresolved";

    private const int BadRequest = 400;
    private const int NotFoundStatus = 404;
    private const int MethodNotAllowed = 405;
    private const int Conflict = 409;
    private const int InternalServerError = 500;

    public int HttpStatus => Code switch
    {
        DaoErrorCode.NotFound => NotFoundStatus,
        DaoErrorCode.OperationUnsupported => MethodNotAllowed,
        DaoErrorCode.UniqueViolation => Conflict,
        DaoErrorCode.InvalidPrimaryKey or DaoErrorCode.SchemaViolation or DaoErrorCode.PrimaryKeyViolation
            or DaoErrorCode.ForeignKeyViolation or DaoErrorCode.InvalidOffset or DaoErrorCode.InvalidSize
            or DaoErrorCode.InvalidUnique or DaoErrorCode.InvalidOptions or DaoErrorCode.ForeignKeysUnresolved
            or DaoErrorCode.ReferencedByOthers => BadRequest,
        _ => InternalServerError,
    };

    public static DaoError InvalidPrimaryKey(JsonObject errors) => new(
        DaoErrorCode.InvalidPrimaryKey,
        InvalidPrimaryKeyName,
        $"invalid primary key: '{LuaPrettyText.Write(errors)}'",
        errors);

    public static DaoError SchemaViolation(ErrorTree errors) => new(
        DaoErrorCode.SchemaViolation,
        SchemaViolationName,
        SchemaViolationText.Format(errors),
        errors.ToJson());

    public static DaoError NotFound(JsonObject primaryKey) => new(
        DaoErrorCode.NotFound,
        NotFoundName,
        $"could not find the entity with primary key '{LuaPrettyText.Write(primaryKey)}'",
        primaryKey);

    public static DaoError NotFoundByField(JsonObject filter) => new(
        DaoErrorCode.NotFound,
        NotFoundName,
        $"could not find the entity with '{LuaPrettyText.Write(filter)}'",
        filter);

    public static DaoError InvalidOffset(string offset, string reason) =>
        new(DaoErrorCode.InvalidOffset, InvalidOffsetName, $"'{offset}' is not a valid offset: {reason}");

    public static DaoError InvalidSize(string message) => new(DaoErrorCode.InvalidSize, InvalidSizeName, message);

    public static DaoError InvalidUnique(string field, string message) =>
        new(DaoErrorCode.InvalidUnique, InvalidUniqueName + field, message);

    public static DaoError InvalidOptions(string option, string message) => new(
        DaoErrorCode.InvalidOptions,
        InvalidOptionsName,
        $"invalid option ({option}: {message})",
        Options: new JsonObject { [option] = message });

    public static DaoError PrimaryKeyViolation(JsonObject primaryKey) => new(
        DaoErrorCode.PrimaryKeyViolation,
        "primary key violation",
        $"primary key violation on key '{LuaPrettyText.Write(primaryKey)}'",
        primaryKey);

    public static DaoError UniqueViolation(JsonObject uniqueKey) => new(
        DaoErrorCode.UniqueViolation,
        "unique constraint violation",
        $"UNIQUE violation detected on '{LuaPrettyText.Write(uniqueKey).Replace("\"userdata: NULL\"", "null", StringComparison.Ordinal)}'",
        uniqueKey);

    public static DaoError ForeignKeyInvalidReference(JsonObject foreignKey, string field, string parent) => new(
        DaoErrorCode.ForeignKeyViolation,
        "foreign key violation",
        $"the foreign key '{LuaPrettyText.Write(foreignKey)}' does not reference an existing '{parent}' entity.",
        new JsonObject { [field] = foreignKey.DeepClone() });

    public static DaoError ForeignKeyRestricted(string parent, string child) => new(
        DaoErrorCode.ForeignKeyViolation,
        "foreign key violation",
        $"an existing '{child}' entity references this '{parent}' entity",
        new JsonObject { ["@referenced_by"] = child });

    public static DaoError DatabaseError(string? message) => new(DaoErrorCode.DatabaseError, "database error", message ?? "database error");

    public static DaoError InvalidWorkspace(string workspaceId) =>
        new(DaoErrorCode.InvalidWorkspace, "invalid workspace", $"invalid workspace '{workspaceId}'");

    public static DaoError ReferencedByOthers(string message) => new(DaoErrorCode.ReferencedByOthers, "referenced by others", message);

    public static DaoError InvalidOptions(JsonObject errors)
    {
        var parts = new List<string>();
        foreach (var (name, value) in errors.OrderBy(static entry => entry.Key, StringComparer.Ordinal))
        {
            if (value is JsonObject nested)
            {
                parts.AddRange(nested.OrderBy(static entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => $"{name}.{entry.Key}: {entry.Value?.GetValue<string>()}"));
            }
            else
            {
                parts.Add($"{name}: {value?.GetValue<string>()}");
            }
        }

        var message = parts.Count == 1 ? $"invalid option ({parts[0]})" : $"{parts.Count} option violations ({string.Join("; ", parts)})";
        return new DaoError(DaoErrorCode.InvalidOptions, InvalidOptionsName, message, Options: errors);
    }

    public static DaoError InvalidForeignKey(JsonObject errors) => new(
        DaoErrorCode.InvalidForeignKey,
        "invalid foreign key",
        $"invalid foreign key: '{LuaPrettyText.Write(errors)}'",
        errors);

    public static DaoError InvalidUniqueGlobal(string name) =>
        new(DaoErrorCode.InvalidUniqueGlobal, "invalid global query", $"unique key {name} is invalid for global query");

    public static DaoError TransformationError(string? message) =>
        new(DaoErrorCode.TransformationError, "transformation error", message ?? "transformation error");

    public static DaoError ForeignKeysUnresolved(JsonObject errors, IReadOnlyList<string> details)
    {
        var message = details.Count == 1 ? $"foreign key unresolved ({details[0]})" : $"{details.Count} foreign keys unresolved ({string.Join("; ", details)})";
        return new DaoError(DaoErrorCode.ForeignKeysUnresolved, ForeignKeysUnresolvedName, message, errors);
    }

    public static DaoError OperationUnsupported(string message) =>
        new(DaoErrorCode.OperationUnsupported, OperationUnsupportedName, message);

    public static DaoError ForeignKeysUnresolved(string field, string uniqueField, string value, string parent)
    {
        var detail = $"the foreign key cannot be resolved with '{LuaPrettyText.Write(new JsonObject { [uniqueField] = value })}' " +
            $"for an existing '{parent}' entity";
        return new DaoError(
            DaoErrorCode.ForeignKeysUnresolved,
            ForeignKeysUnresolvedName,
            $"foreign key unresolved ({field}.{uniqueField}: {detail})",
            new JsonObject { [field] = new JsonObject { [uniqueField] = detail } });
    }

    public JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["code"] = (int)Code,
            ["name"] = Name,
            ["message"] = Message,
        };
        if (Fields is not null)
        {
            json["fields"] = Fields.DeepClone();
        }

        if (Options is not null)
        {
            json["options"] = Options.DeepClone();
        }

        return json;
    }
}
