namespace WoodRun.Plugins.Auth.Session;

internal sealed record SessionStorageWrite(
    string Key,
    string Value,
    double Ttl,
    long CurrentTime,
    string? OldKey,
    double StaleTtl,
    IReadOnlyList<(string Audience, string Subject)>? Metadata,
    bool Remember);
