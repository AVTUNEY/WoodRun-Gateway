namespace WoodRun.Proxy.Plugins;

internal sealed record RoutePlugins(PluginEntry[] Entries, bool DependsOnConsumer, PhaseLists Collected);
