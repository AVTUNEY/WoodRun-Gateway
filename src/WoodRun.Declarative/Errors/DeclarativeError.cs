using System.Text.Json.Nodes;
using WoodRun.Declarative.Lua;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Errors;

public sealed class DeclarativeError
{
    public const int Code = 14;
    public const string Name = "invalid declarative configuration";
    public const string ParseErrorKey = "error";

    private const string MessagePrefix = "declarative config is invalid: ";

    private DeclarativeError(ErrorTree fields, JsonArray? flattenedErrors)
    {
        Fields = fields;
        FlattenedErrors = flattenedErrors;
        Message = MessagePrefix + LuaTableWriter.Write(fields);
    }

    public string Message { get; }

    public ErrorTree Fields { get; }

    public JsonArray? FlattenedErrors { get; }

    public static DeclarativeError Create(ErrorTree errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new DeclarativeError(errors, null);
    }

    public static DeclarativeError ParseFailure(string error)
    {
        var errors = new ErrorTree();
        errors.Set(ParseErrorKey, error);
        return new DeclarativeError(errors, null);
    }

    internal static DeclarativeError Flattened(ErrorTree errors, JsonArray flattenedErrors) => new(errors, flattenedErrors);

    public JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["code"] = Code,
            ["name"] = Name,
            ["message"] = Message,
            ["fields"] = Fields.IsEmpty ? new JsonObject() : Fields.ToJson(),
        };
        if (FlattenedErrors is not null)
        {
            json["flattened_errors"] = FlattenedErrors.DeepClone();
        }

        return json;
    }
}
