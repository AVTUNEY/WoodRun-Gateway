namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeCacheEntry(object? Value, DateTimeOffset ExpiresAt);
