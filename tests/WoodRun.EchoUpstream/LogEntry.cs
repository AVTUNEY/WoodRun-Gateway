namespace WoodRun.EchoUpstream;

public sealed record LogEntry(string Body, IReadOnlyList<KeyValuePair<string, string>> Headers);
