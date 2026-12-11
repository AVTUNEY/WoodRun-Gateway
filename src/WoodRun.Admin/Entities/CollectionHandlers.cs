using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Paging;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class CollectionHandlers(EntityResponder responder)
{
    public async Task GetAsync(HttpContext context, AdminEntity entity)
    {
        if (await PageOrRespondAsync(context, entity, null) is { } page)
        {
            var next = PageBody.CollectionNext(entity.CollectionName, page.Result.Offset, page.Query);
            await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, PageBody.Create(page.Result.Rows, page.Result.Offset, next));
        }
    }

    public async Task GetNestedAsync(HttpContext context, NestedRelation relation, string parentKey, string rawParentKey)
    {
        if (await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(parentKey)) is not { } parent)
        {
            return;
        }

        if (await PageOrRespondAsync(context, relation.Child, new PageParent(relation, parent)) is { } page)
        {
            var next = PageBody.NestedNext(relation.Parent.CollectionName, rawParentKey, relation.Child.NestedCollectionName, page.Result.Offset);
            await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, PageBody.Create(page.Result.Rows, page.Result.Offset, next));
        }
    }

    public async Task PostAsync(HttpContext context, AdminEntity entity)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, entity) is { } request)
        {
            await EntityResponder.RespondAsync(context, await responder.Store.InsertAsync(entity, request, context.RequestAborted), StatusCodes.Status201Created);
        }
    }

    public async Task PostNestedAsync(HttpContext context, NestedRelation relation, string parentKey)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, relation.Child) is not { } request
            || await responder.SelectOrRespondAsync(context, relation.Parent, EntityKey.FromPath(parentKey)) is not { } parent)
        {
            return;
        }

        request.Values[relation.ForeignField] = EntityResponder.PrimaryKeyOf(parent);
        await EntityResponder.RespondAsync(context, await responder.Store.InsertAsync(relation.Child, request, context.RequestAborted), StatusCodes.Status201Created);
    }

    private async Task<(StorePage Result, PageQuery Query)?> PageOrRespondAsync(HttpContext context, AdminEntity entity, PageParent? parent)
    {
        var arguments = RequestArguments.Uri(context, entity.Schema);
        var (query, error) = PageQuery.Parse(arguments, entity, checkSizeRange: parent is null || !TargetPager.Applies(parent.Relation));
        if (error is not null)
        {
            await AdminResponse.ErrorAsync(context, error);
            return null;
        }

        var page = await responder.Store.PageAsync(entity, query!, parent, context.RequestAborted);
        if (page.Error is { } pageError)
        {
            await AdminResponse.ErrorAsync(context, pageError);
            return null;
        }

        return (page.Value!, query!);
    }
}
