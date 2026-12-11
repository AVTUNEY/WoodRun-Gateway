namespace WoodRun.Pdk.Plugins;

public interface IGatewayStatistics
{
    IReadOnlyDictionary<string, long> Connections();

    IReadOnlyList<UpstreamHealthReport> UpstreamHealth();
}
