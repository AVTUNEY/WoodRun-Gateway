using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class ForeignEntityHandlers(EntityResponder responder)
{
    public async Task GetAsync(HttpContext context, NestedRelation relation, string childKey)
    {
        if (await ForeignKeyOrRespondAsync(context, relation, childKey) is not { } foreignKey)
        {
            return;
        }

        if (await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPrimaryKey(foreignKey)) is { } parent)
        {
            await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, parent);
        }
    }

    public async Task PutAsync(HttpContext context, NestedRelation relation, string childKey)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, relation.Parent) is not { } request
            || await responder.SelectOrRespondAsync(context, relation.Child, EntityKey.FromPath(childKey)) is not { } child)
        {
            return;
        }

        var foreignKey = EntityResponder.ForeignKeyOf(child, relation.ForeignField)?.DeepClone() as JsonObject;
        var key = foreignKey ?? new JsonObject { [AdminEntity.IdField] = Guid.NewGuid().ToString() };
        var upserted = await responder.Store.UpsertAsync(relation.Parent, EntityKey.FromPrimaryKey(key), request, context.RequestAborted);
        if (await EntityResponder.ValueOrRespondAsync(context, upserted) is not { } parent)
        {
            return;
        }

        if (foreignKey is null && await AssociateAsync(context, relation, child, parent) is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return;
        }

        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, parent);
    }

    public async Task PatchAsync(HttpContext context, NestedRelation relation, string childKey)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, relation.Parent) is not { } request
            || await ForeignKeyOrRespondAsync(context, relation, childKey) is not { } foreignKey)
        {
            return;
        }

        var result = await responder.Store.UpdateAsync(relation.Parent, EntityKey.FromPrimaryKey(foreignKey), request, context.RequestAborted);
        await EntityResponder.RespondAsync(context, result, StatusCodes.Status200OK);
    }

    public async Task DeleteAsync(HttpContext context, NestedRelation relation, string childKey)
    {
        if (await ForeignKeyOrRespondAsync(context, relation, childKey) is not null)
        {
            await AdminResponse.MethodNotAllowedAsync(context);
        }
    }

    private async Task<WoodRun.Schema.Errors.DaoError?> AssociateAsync(HttpContext context, NestedRelation relation, JsonObject child, JsonObject parent)
    {
        var values = new JsonObject { [relation.ForeignField] = EntityResponder.PrimaryKeyOf(parent) };
        var key = EntityKey.FromPrimaryKey(EntityResponder.PrimaryKeyOf(child));
        var result = await responder.Store.UpdateAsync(relation.Child, key, new WriteRequest(values, null), context.RequestAborted);
        return result.Error;
    }

    private async Task<JsonObject?> ForeignKeyOrRespondAsync(HttpContext context, NestedRelation relation, string childKey)
    {
        if (await responder.SelectOrRespondAsync(context, relation.Child, EntityKey.FromPath(childKey)) is not { } child)
        {
            return null;
        }

        if (EntityResponder.ForeignKeyOf(child, relation.ForeignField) is not { } foreignKey)
        {
            await AdminResponse.NotFoundAsync(context);
            return null;
        }

        return (JsonObject)foreignKey.DeepClone();
    }
}
