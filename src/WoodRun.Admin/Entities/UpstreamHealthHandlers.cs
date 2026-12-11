using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;
using WoodRun.Admin.Paging;
using WoodRun.Admin.Stores;
using WoodRun.Core.Tools;

namespace WoodRun.Admin.Entities;

internal sealed class UpstreamHealthHandlers(EntityResponder responder, GatewayNode node)
{
    public const string HealthSegment = "health";
    public const string HealthyAction = "healthy";
    public const string UnhealthyAction = "unhealthy";
    public const string PostHealthChannel = "balancer:post_health";

    private const string BalancerHealthArgument = "balancer_health";
    private const int DefaultPort = 8000;

    public async Task HealthAsync(HttpContext context, NestedRelation targets, string upstreamKey, string rawUpstreamKey)
    {
        if (await responder.SelectOrRespondAsync(context, targets.Parent, EntityKey.FromPath(upstreamKey)) is not { } upstream)
        {
            return;
        }

        var arguments = RequestArguments.Uri(context, targets.Child.Schema);
        var id = EntityResponder.IdOf(upstream)!;
        if (arguments[BalancerHealthArgument] is { } flag && LuaTable.KeyText(flag) == "1")
        {
            var body = new JsonObject { ["data"] = node.UpstreamHealth?.Balancer(id), ["next"] = null, ["node_id"] = node.Info.NodeId };
            await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, WithoutNullData(body));
            return;
        }

        await PageAsync(context, targets, upstream, arguments, rawUpstreamKey);
    }

    public async Task SetHealthAsync(HttpContext context, NestedRelation targets, string upstreamKey, string targetKey, string? address, bool healthy)
    {
        if (await responder.SelectOrRespondAsync(context, targets.Parent, EntityKey.FromPath(upstreamKey)) is not { } upstream)
        {
            return;
        }

        var found = EntityLookup.IsValidUuid(targetKey)
            ? await responder.Store.SelectAsync(targets.Child, EntityKey.FromPath(targetKey), context.RequestAborted)
            : await responder.Store.SelectTargetAsync(new PageParent(targets, upstream), targetKey, context.RequestAborted);
        if (found.Error is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return;
        }

        if (found.Value is not { } target || !EntityResponder.BelongsTo(target, targets.ForeignField, upstream))
        {
            await AdminResponse.NotFoundAsync(context);
            return;
        }

        await PostHealthAsync(context, upstream, target, address, healthy);
    }

    private async Task PostHealthAsync(HttpContext context, JsonObject upstream, JsonObject target, string? address, bool healthy)
    {
        var targetHost = HostAddresses.Normalize(target["target"]?.GetValue<string>() ?? "").Host;
        var hostname = targetHost?.Host ?? "";
        var (ip, port) = address is null ? (null, targetHost?.Port ?? DefaultPort) : Address(address);
        var upstreamId = EntityResponder.IdOf(upstream)!;
        var error = node.UpstreamHealth is { } health
            ? health.SetHealth(upstreamId, hostname, port, ip, healthy)
            : $"Upstream {upstream["name"]} has no balancer";
        if (error is not null)
        {
            await AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, error);
            return;
        }

        if (node.Database?.SyncParts.Events is { } events)
        {
            var packet = string.Join('|', hostname, ip ?? "", port.ToString(CultureInfo.InvariantCulture), healthy ? "1" : "0", upstreamId, upstream["name"]?.GetValue<string>() ?? "");
            await events.BroadcastAsync(PostHealthChannel, packet, context.RequestAborted);
        }

        await AdminResponse.EmptyAsync(context, StatusCodes.Status204NoContent);
    }

    private async Task PageAsync(HttpContext context, NestedRelation targets, JsonObject upstream, LuaTable arguments, string rawUpstreamKey)
    {
        var (query, error) = PageQuery.Parse(arguments, targets.Child, checkSizeRange: false);
        var page = error is null ? await responder.Store.PageAsync(targets.Child, query!, new PageParent(targets, upstream), context.RequestAborted) : default;
        if ((error ?? page.Error) is { } failure)
        {
            await AdminResponse.ErrorAsync(context, failure);
            return;
        }

        var health = node.UpstreamHealth?.Targets(EntityResponder.IdOf(upstream)!);
        var rows = page.Value!.Rows.Select(row => TargetHealthRows.Annotate(row, health)).ToList();
        var offset = page.Value.Offset;
        var next = offset is null ? null : $"/{targets.Parent.CollectionName}/{rawUpstreamKey}/{HealthSegment}?offset={UriEscaping.Escape(offset)}";
        var body = PageBody.Create(rows, offset, next);
        body["node_id"] = node.Info.NodeId;
        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, body);
    }

    private static (string? Ip, int Port) Address(string address)
    {
        var normalized = HostAddresses.Normalize(address).Host;
        return (normalized?.Host, normalized?.Port ?? DefaultPort);
    }

    private static JsonObject WithoutNullData(JsonObject body)
    {
        if (body["data"] is null)
        {
            body.Remove("data");
        }

        return body;
    }
}
