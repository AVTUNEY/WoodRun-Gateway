using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed class PluginCombos(LoadedPlugin plugin)
{
    private readonly Dictionary<string, ConfiguredHandler> _byKey = new(StringComparer.Ordinal);
    private readonly HashSet<string> _consumers = new(StringComparer.Ordinal);

    public LoadedPlugin Plugin { get; } = plugin;

    public ConfiguredHandler? Global => _byKey.GetValueOrDefault(Key(null, null, null));

    public IReadOnlyCollection<string> Consumers => _consumers;

    public bool HasLogPhase { get; private set; }

    public IReadOnlyList<IPluginHandler> Handlers => [.. _byKey.Values.Select(static item => item.Handler)];

    public void Add(string? routeId, string? serviceId, string? consumerId, IPluginHandler handler, string id = "")
    {
        HasLogPhase |= handler is ILogPhase;
        _byKey[Key(routeId, serviceId, consumerId)] = new ConfiguredHandler(id, handler);
        if (consumerId is not null)
        {
            _consumers.Add(consumerId);
        }
    }

    public ConfiguredHandler? Lookup(string? routeId, string? serviceId, string? consumerId)
    {
        var scopes = Plugin.Scopes;
        var route = scopes.NoRoute ? null : routeId;
        var service = scopes.NoService ? null : serviceId;
        var consumer = scopes.NoConsumer ? null : consumerId;
        return Find(route is not null && service is not null && consumer is not null, route, service, consumer)
            ?? Find(route is not null && consumer is not null, route, null, consumer)
            ?? Find(service is not null && consumer is not null, null, service, consumer)
            ?? Find(route is not null && service is not null, route, service, null)
            ?? Find(consumer is not null, null, null, consumer)
            ?? Find(route is not null, route, null, null)
            ?? Find(service is not null, null, service, null)
            ?? Global;
    }

    private ConfiguredHandler? Find(bool applies, string? routeId, string? serviceId, string? consumerId) =>
        applies ? _byKey.GetValueOrDefault(Key(routeId, serviceId, consumerId)) : null;

    private static string Key(string? routeId, string? serviceId, string? consumerId) =>
        string.Concat(routeId, ":", serviceId, ":", consumerId);
}
