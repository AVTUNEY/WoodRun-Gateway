namespace WoodRun.Spikes.ConnectOverride.Harness;

internal sealed record ForwardRequest(string Path, string ClientHost, long BodyLength);
