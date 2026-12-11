using WoodRun.Pdk.Streams;

namespace WoodRun.Pdk.Plugins;

public interface IPrereadPhase
{
    ValueTask PrereadAsync(StreamContext context);
}
