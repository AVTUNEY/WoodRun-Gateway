namespace WoodRun.Core.Sessions;

public sealed record SessionRecord(string Id, string SessionId, long? Expires, string? Data);
