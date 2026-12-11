namespace WoodRun.Pdk.Plugins;

public interface IConfigurablePlugin
{
    void Configure(IReadOnlyList<IPluginHandler> handlers);
}
