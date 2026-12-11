using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class NestedEntityHandlers(EntityResponder responder)
{
    public async Task GetAsync(HttpContext context, NestedRelation relation, string parentKey, string childKey)
    {
        if (await ChildOrRespondAsync(context, relation, parentKey, childKey) is { } child)
        {
            await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, child);
        }
    }

    public async Task PutAsync(HttpContext context, NestedRelation relation, string parentKey, string childKey, Action<WriteRequest>? prepare = null)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, relation.Child) is not { } request
            || await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(parentKey)) is not { } parent)
        {
            return;
        }

        prepare?.Invoke(request);
        request.Values[relation.ForeignField] = EntityResponder.PrimaryKeyOf(parent);
        var result = await responder.Store.UpsertAsync(relation.Child, EntityKey.FromPath(childKey), request, context.RequestAborted);
        await EntityResponder.RespondAsync(context, result, StatusCodes.Status200OK);
    }

    public async Task PatchAsync(HttpContext context, NestedRelation relation, string parentKey, string childKey, Func<HttpContext, Task<WriteRequest?>>? read = null)
    {
        if (await (read ?? (http => WriteArguments.ReadOrRespondAsync(http, relation.Child)))(context) is not { } request
            || await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(parentKey)) is not { } parent)
        {
            return;
        }

        if (!request.Values.ContainsKey(relation.ForeignField))
        {
            request.Values[relation.ForeignField] = EntityResponder.PrimaryKeyOf(parent);
        }

        if (await OwnedChildOrRespondAsync(context, relation, parent, childKey) is null)
        {
            return;
        }

        var result = await responder.Store.UpdateAsync(relation.Child, EntityKey.FromPath(childKey), request, context.RequestAborted);
        await EntityResponder.RespondAsync(context, result, StatusCodes.Status200OK);
    }

    public async Task DeleteAsync(HttpContext context, NestedRelation relation, string parentKey, string childKey)
    {
        if (await ChildOrRespondAsync(context, relation, parentKey, childKey) is null)
        {
            return;
        }

        var result = await responder.Store.DeleteAsync(relation.Child, EntityKey.FromPath(childKey), context.RequestAborted);
        await EntityResponder.RespondDeletedAsync(context, result);
    }

    private async Task<JsonObject?> ChildOrRespondAsync(HttpContext context, NestedRelation relation, string parentKey, string childKey)
    {
        var parent = await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(parentKey));
        return parent is null ? null : await OwnedChildOrRespondAsync(context, relation, parent, childKey);
    }

    private async Task<JsonObject?> OwnedChildOrRespondAsync(HttpContext context, NestedRelation relation, JsonObject parent, string childKey)
    {
        if (await responder.SelectOrRespondAsync(context, relation.Child, EntityKey.FromPath(childKey)) is not { } child)
        {
            return null;
        }

        if (!EntityResponder.BelongsTo(child, relation.ForeignField, parent))
        {
            await AdminResponse.NotFoundAsync(context);
            return null;
        }

        return child;
    }
}
