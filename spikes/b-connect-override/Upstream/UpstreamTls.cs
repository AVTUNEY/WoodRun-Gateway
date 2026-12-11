namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal sealed record UpstreamTls(string? ServerName, string VerifyName, bool Verify, bool Http2);
