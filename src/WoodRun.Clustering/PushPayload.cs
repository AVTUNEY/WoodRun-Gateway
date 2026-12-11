namespace WoodRun.Clustering;

public sealed record PushPayload(byte[] Message, string Hash, IReadOnlySet<string> ConfiguredPlugins);
