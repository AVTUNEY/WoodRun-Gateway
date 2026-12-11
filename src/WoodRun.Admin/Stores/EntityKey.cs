using System.Text.Json.Nodes;

namespace WoodRun.Admin.Stores;

internal sealed record EntityKey
{
    private EntityKey(string? text, JsonObject? primaryKey)
    {
        Text = text;
        PrimaryKey = primaryKey;
    }

    public string? Text { get; }

    public JsonObject? PrimaryKey { get; }

    public static EntityKey FromPath(string text) => new(text, null);

    public static EntityKey FromPrimaryKey(JsonObject primaryKey) => new(null, primaryKey);
}
