using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Dao;

internal static class ErrorText
{
    public static string Of(ErrorValue error) => error switch
    {
        ErrorMessage message => message.Text,
        ErrorTree tree => tree.ToJson() is JsonObject json ? LuaPrettyText.Write(json) : tree.ToString(),
        _ => error.ToString() ?? "",
    };

    public static JsonObject Tree(string field, ErrorValue error) =>
        error is ErrorTree tree && tree.ToJson() is JsonObject json ? json : new JsonObject { [field] = Of(error) };
}
