using System.Text.Json.Nodes;
using WoodRun.Admin.Entities;

namespace WoodRun.Admin.Stores;

internal sealed record PageParent(NestedRelation Relation, JsonObject Entity)
{
    public string Id => Entity[AdminEntity.IdField]?.GetValue<string>() ?? "";
}
