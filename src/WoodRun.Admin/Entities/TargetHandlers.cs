using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Paging;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class TargetHandlers(EntityResponder responder)
{
    private const string AllSegment = "all";

    public static bool Applies(NestedRelation relation) => TargetPager.Applies(relation);

    public Task DispatchAsync(HttpContext context, NestedRelation relation, string upstreamKey, string rawUpstreamKey, string targetKey) =>
        targetKey == AllSegment
            ? new MethodTable().On(HttpMethods.Get, http => AllAsync(http, relation, upstreamKey, rawUpstreamKey)).DispatchAsync(context)
            : new MethodTable()
                .On(HttpMethods.Get, http => WithTargetAsync(http, relation, upstreamKey, targetKey, static (http, _, target) => AdminResponse.JsonAsync(http, StatusCodes.Status200OK, target)))
                .On(HttpMethods.Put, http => WithTargetAsync(http, relation, upstreamKey, targetKey, UpdateAsync))
                .On(HttpMethods.Patch, http => WithTargetAsync(http, relation, upstreamKey, targetKey, UpdateAsync))
                .On(HttpMethods.Delete, http => WithTargetAsync(http, relation, upstreamKey, targetKey, DeleteAsync))
                .DispatchAsync(context);

    private async Task AllAsync(HttpContext context, NestedRelation relation, string upstreamKey, string rawUpstreamKey)
    {
        if (await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(upstreamKey)) is not { } upstream)
        {
            return;
        }

        var (query, error) = PageQuery.Parse(RequestArguments.Uri(context, relation.Child.Schema), relation.Child);
        var page = error is null ? await responder.Store.PageAllTargetsAsync(new PageParent(relation, upstream), query!, context.RequestAborted) : default;
        if ((error ?? page.Error) is { } failure)
        {
            await AdminResponse.ErrorAsync(context, failure);
            return;
        }

        var offset = page.Value!.Offset;
        var next = offset is null ? null : $"/{relation.Parent.CollectionName}/{rawUpstreamKey}/{relation.Child.CollectionName}/{AllSegment}?offset={UriEscaping.Escape(offset)}";
        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, PageBody.Create(page.Value.Rows, offset, next));
    }

    private async Task WithTargetAsync(HttpContext context, NestedRelation relation, string upstreamKey, string targetKey, Func<HttpContext, NestedRelation, JsonObject, Task> callback)
    {
        if (await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(upstreamKey)) is not { } upstream)
        {
            return;
        }

        var found = EntityLookup.IsValidUuid(targetKey)
            ? await responder.Store.SelectAsync(relation.Child, EntityKey.FromPath(targetKey), context.RequestAborted)
            : await responder.Store.SelectTargetAsync(new PageParent(relation, upstream), targetKey, context.RequestAborted);
        if (found.Error is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return;
        }

        if (found.Value is not { } target || !EntityResponder.BelongsTo(target, relation.ForeignField, upstream))
        {
            await AdminResponse.NotFoundAsync(context);
            return;
        }

        await callback(context, relation, target);
    }

    private async Task UpdateAsync(HttpContext context, NestedRelation relation, JsonObject target)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, relation.Child) is not { } request)
        {
            return;
        }

        var key = EntityKey.FromPrimaryKey(EntityResponder.PrimaryKeyOf(target));
        var result = await responder.Store.UpdateAsync(relation.Child, key, request, context.RequestAborted);
        await EntityResponder.RespondAsync(context, result, StatusCodes.Status200OK);
    }

    private async Task DeleteAsync(HttpContext context, NestedRelation relation, JsonObject target)
    {
        var key = EntityKey.FromPrimaryKey(EntityResponder.PrimaryKeyOf(target));
        await EntityResponder.RespondDeletedAsync(context, await responder.Store.DeleteAsync(relation.Child, key, context.RequestAborted));
    }
}
