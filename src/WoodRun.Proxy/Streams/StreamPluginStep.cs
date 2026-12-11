using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Streams;

internal readonly record struct StreamPluginStep(string Name, IPrereadPhase? Preread, IStreamLogPhase? Log);
