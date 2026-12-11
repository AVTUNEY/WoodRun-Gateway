using System.Text.Json.Nodes;
using WoodRun.Admin.Entities;

namespace WoodRun.Admin.Stores;

internal sealed record ResolvedKey(JsonObject? PrimaryKey, string? Field, string? Value)
{
    public bool IsEndpointKey => Field is not null;

    public static ResolvedKey Of(AdminEntity entity, EntityKey key)
    {
        if (key.PrimaryKey is { } primaryKey)
        {
            return new ResolvedKey(primaryKey, null, null);
        }

        var text = key.Text ?? "";
        if (!EntityLookup.IsValidUuid(text) && entity.EndpointKey is { } field)
        {
            return new ResolvedKey(null, field, text);
        }

        return new ResolvedKey(new JsonObject { [AdminEntity.IdField] = text }, null, null);
    }
}
