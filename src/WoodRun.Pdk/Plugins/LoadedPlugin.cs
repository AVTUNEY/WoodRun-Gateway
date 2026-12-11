namespace WoodRun.Pdk.Plugins;

public sealed record LoadedPlugin(IPluginDefinition Definition, PluginScopes Scopes)
{
    public string Name => Definition.Name;

    public int Priority => Definition.Priority;
}
