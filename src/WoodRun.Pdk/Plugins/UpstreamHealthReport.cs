namespace WoodRun.Pdk.Plugins;

public sealed record UpstreamHealthReport(string Upstream, string Target, string? Address, string State);
