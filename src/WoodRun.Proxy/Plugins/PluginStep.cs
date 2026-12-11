namespace WoodRun.Proxy.Plugins;

internal readonly record struct PluginStep<T>(string Name, T Handler, string Id = "");
