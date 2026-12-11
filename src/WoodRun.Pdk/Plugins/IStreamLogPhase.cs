using WoodRun.Pdk.Streams;

namespace WoodRun.Pdk.Plugins;

public interface IStreamLogPhase
{
    void Log(StreamContext context);
}
