using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class AclKeys(EntityResponder responder)
{
    public const string EntityName = "acls";

    private const string ConsumerField = "consumer";
    private const string GroupField = "group";

    public async Task<(string? Id, string? Group)> ResolveOrRespondAsync(HttpContext context, NestedRelation relation, string consumerKey, string aclKey)
    {
        if (EntityLookup.IsValidUuid(aclKey))
        {
            return (aclKey, null);
        }

        var consumerId = consumerKey;
        if (!EntityLookup.IsValidUuid(consumerKey))
        {
            var selected = await responder.Store.SelectAsync(relation.Parent, EntityKey.FromPath(consumerKey), context.RequestAborted);
            if (selected.Error is { } selectError)
            {
                await AdminResponse.ErrorAsync(context, selectError);
                return (null, null);
            }

            if (EntityResponder.IdOf(selected.Value) is not { } selectedId)
            {
                await AdminResponse.ErrorNotFoundAsync(context);
                return (null, null);
            }

            consumerId = selectedId;
        }

        var values = new JsonObject { [ConsumerField] = new JsonObject { [AdminEntity.IdField] = consumerId }, [GroupField] = aclKey };
        var found = await responder.Store.SelectByCacheKeyAsync(relation.Child, values, context.RequestAborted);
        if (found.Error is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return (null, null);
        }

        if (EntityResponder.IdOf(found.Value) is { } id)
        {
            return (id, aclKey);
        }

        if (!HttpMethods.IsPut(context.Request.Method))
        {
            await AdminResponse.ErrorNotFoundAsync(context);
            return (null, null);
        }

        return (Guid.NewGuid().ToString(), aclKey);
    }

    public static void PrepareGroup(WriteRequest request, string? group)
    {
        if (group is not null && !request.Values.ContainsKey(GroupField))
        {
            request.Values[GroupField] = group;
        }
    }
}
