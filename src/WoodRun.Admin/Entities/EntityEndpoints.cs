using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class EntityEndpoints
{
    private const string EnabledPlugins = "enabled";
    private const string EnabledPluginsField = "enabled_plugins";

    private readonly GatewayNode _node;
    private readonly CollectionHandlers _collections;
    private readonly EntityHandlers _entities;
    private readonly NestedEntityHandlers _nested;
    private readonly ForeignEntityHandlers _foreign;
    private readonly ConsumerSearch _consumers;
    private readonly CertificateKeys _certificates;
    private readonly TargetHandlers _targets;
    private readonly TagHandlers _tags;
    private readonly PluginPatch _plugins;
    private readonly AclKeys _acls;
    private readonly UpstreamHealthHandlers _health;

    public EntityEndpoints(GatewayNode node)
    {
        _node = node;
        var responder = new EntityResponder(node.Store);
        _collections = new CollectionHandlers(responder);
        _entities = new EntityHandlers(responder);
        _nested = new NestedEntityHandlers(responder);
        _foreign = new ForeignEntityHandlers(responder);
        _consumers = new ConsumerSearch(responder, _collections);
        _certificates = new CertificateKeys(responder, node.Catalog);
        _targets = new TargetHandlers(responder);
        _tags = new TagHandlers(responder);
        _plugins = new PluginPatch(responder);
        _acls = new AclKeys(responder);
        _health = new UpstreamHealthHandlers(responder, node);
    }

    public Task HandleAsync(HttpContext context, string[] raw)
    {
        if (_node.Catalog.FindByCollection(raw[0]) is not { } entity || DisabledEndpoints.Matches(raw))
        {
            return AdminResponse.NotFoundAsync(context);
        }

        var keys = Array.ConvertAll(raw, Uri.UnescapeDataString);
        return entity.Name == EntityCatalog.Certificates && raw.Length > 1
            ? CertificateAsync(context, entity, raw, keys)
            : Dispatch(context, entity, raw, keys);
    }

    private async Task CertificateAsync(HttpContext context, AdminEntity entity, string[] raw, string[] keys)
    {
        var (id, sniName) = await _certificates.ResolveOrRespondAsync(context, keys[1]);
        if (id is null)
        {
            return;
        }

        raw[1] = keys[1] = id;
        if (raw.Length > 2)
        {
            await Dispatch(context, entity, raw, keys);
            return;
        }

        await new MethodTable()
            .On(HttpMethods.Get, http => _entities.GetAsync(http, entity, id))
            .On(HttpMethods.Put, http => _entities.PutAsync(http, entity, id, request => CertificateKeys.PrepareSnis(request, sniName, isPut: true)))
            .On(HttpMethods.Patch, http => _entities.PatchAsync(http, entity, id, request => CertificateKeys.PrepareSnis(request, sniName, isPut: false)))
            .On(HttpMethods.Delete, http => _entities.DeleteAsync(http, entity, id))
            .DispatchAsync(context);
    }

    private Task Dispatch(HttpContext context, AdminEntity entity, string[] raw, string[] keys) =>
        raw.Length switch
        {
            1 => Collection(entity).DispatchAsync(context),
            2 when entity.Name == PluginPatch.EntityName && keys[1] == EnabledPlugins => new MethodTable().On(HttpMethods.Get, EnabledPluginsAsync).DispatchAsync(context),
            2 when entity.Name == TagHandlers.EntityName => Entity(entity, keys[1]).On(HttpMethods.Get, http => _tags.GetAsync(http, entity, keys[1], raw[1])).DispatchAsync(context),
            2 => Entity(entity, keys[1]).DispatchAsync(context),
            3 => ThreeSegments(context, entity, keys, raw[1]),
            4 => FourSegments(context, entity, keys, raw[1]),
            5 or 6 => HealthRoute(context, entity, keys),
            _ => AdminResponse.NotFoundAsync(context),
        };

    private Task EnabledPluginsAsync(HttpContext context)
    {
        var names = new JsonArray([.. _node.Info.AvailablePlugins.Keys.Select(static name => (JsonNode?)JsonValue.Create(name))]);
        return AdminResponse.JsonAsync(context, StatusCodes.Status200OK, new JsonObject { [EnabledPluginsField] = names });
    }

    private Func<HttpContext, Task<WriteRequest?>>? PluginReader(AdminEntity entity, string key) =>
        entity.Name == PluginPatch.EntityName ? http => _plugins.ReadOrRespondAsync(http, entity, key) : null;

    private MethodTable Collection(AdminEntity entity) => new MethodTable()
        .On(HttpMethods.Get, context => entity.Name == EntityCatalog.Consumers ? _consumers.GetAsync(context, entity) : _collections.GetAsync(context, entity))
        .On(HttpMethods.Post, context => _collections.PostAsync(context, entity));

    private MethodTable Entity(AdminEntity entity, string key) => new MethodTable()
        .On(HttpMethods.Get, context => _entities.GetAsync(context, entity, key))
        .On(HttpMethods.Put, context => _entities.PutAsync(context, entity, key))
        .On(HttpMethods.Patch, context => _entities.PatchAsync(context, entity, key, read: PluginReader(entity, key)))
        .On(HttpMethods.Delete, context => _entities.DeleteAsync(context, entity, key));

    private Task HealthRoute(HttpContext context, AdminEntity entity, string[] keys)
    {
        if (_node.Catalog.FindNested(entity, keys[2]) is not { } nested || !TargetHandlers.Applies(nested)
            || keys[^1] is not (UpstreamHealthHandlers.HealthyAction or UpstreamHealthHandlers.UnhealthyAction))
        {
            return AdminResponse.NotFoundAsync(context);
        }

        var address = keys.Length == 6 ? keys[4] : null;
        var healthy = keys[^1] == UpstreamHealthHandlers.HealthyAction;
        return new MethodTable().On(HttpMethods.Put, http => _health.SetHealthAsync(http, nested, keys[1], keys[3], address, healthy)).DispatchAsync(context);
    }

    private Task ThreeSegments(HttpContext context, AdminEntity entity, string[] keys, string rawKey)
    {
        if (keys[2] == UpstreamHealthHandlers.HealthSegment && _node.Catalog.FindNested(entity, EntityCatalog.Targets) is { } targets && TargetHandlers.Applies(targets))
        {
            return new MethodTable().On(HttpMethods.Get, http => _health.HealthAsync(http, targets, keys[1], rawKey)).DispatchAsync(context);
        }

        if (_node.Catalog.FindNested(entity, keys[2]) is { } nested)
        {
            return new MethodTable()
                .On(HttpMethods.Get, http => _collections.GetNestedAsync(http, nested, keys[1], rawKey))
                .On(HttpMethods.Post, http => _collections.PostNestedAsync(http, nested, keys[1]))
                .DispatchAsync(context);
        }

        if (_node.Catalog.FindForeign(entity, keys[2]) is { } foreign)
        {
            return new MethodTable()
                .On(HttpMethods.Get, http => _foreign.GetAsync(http, foreign, keys[1]))
                .On(HttpMethods.Put, http => _foreign.PutAsync(http, foreign, keys[1]))
                .On(HttpMethods.Patch, http => _foreign.PatchAsync(http, foreign, keys[1]))
                .On(HttpMethods.Delete, http => _foreign.DeleteAsync(http, foreign, keys[1]))
                .DispatchAsync(context);
        }

        return AdminResponse.NotFoundAsync(context);
    }

    private Task FourSegments(HttpContext context, AdminEntity entity, string[] keys, string rawKey)
    {
        if (_node.Catalog.FindNested(entity, keys[2]) is not { } nested)
        {
            return AdminResponse.NotFoundAsync(context);
        }

        if (TargetHandlers.Applies(nested))
        {
            return _targets.DispatchAsync(context, nested, keys[1], rawKey, keys[3]);
        }

        return nested is { Child.Name: AclKeys.EntityName, Parent.Name: EntityCatalog.Consumers }
            ? AclAsync(context, nested, keys)
            : Nested(nested, keys, null).DispatchAsync(context);
    }

    private async Task AclAsync(HttpContext context, NestedRelation nested, string[] keys)
    {
        var (id, group) = await _acls.ResolveOrRespondAsync(context, nested, keys[1], keys[3]);
        if (id is not null)
        {
            keys[3] = id;
            await Nested(nested, keys, request => AclKeys.PrepareGroup(request, group)).DispatchAsync(context);
        }
    }

    private MethodTable Nested(NestedRelation nested, string[] keys, Action<WriteRequest>? preparePut) =>
        new MethodTable()
            .On(HttpMethods.Get, http => _nested.GetAsync(http, nested, keys[1], keys[3]))
            .On(HttpMethods.Put, http => _nested.PutAsync(http, nested, keys[1], keys[3], preparePut))
            .On(HttpMethods.Patch, http => _nested.PatchAsync(http, nested, keys[1], keys[3], PluginReader(nested.Child, keys[3])))
            .On(HttpMethods.Delete, http => _nested.DeleteAsync(http, nested, keys[1], keys[3]));
}
