using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed record ConfiguredHandler(string Id, IPluginHandler Handler);
