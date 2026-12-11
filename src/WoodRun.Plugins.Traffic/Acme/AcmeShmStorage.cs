namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeShmStorage(AcmeShmZone zone) : IAcmeStorage
{
    public Task<string?> AddAsync(string key, string value, double? ttl, CancellationToken cancellationToken) =>
        Task.FromResult(zone.Add(key, value, ttl));

    public Task<string?> SetAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        zone.Set(key, value, ttl);
        return Task.FromResult<string?>(null);
    }

    public Task<string?> DeleteAsync(string key, CancellationToken cancellationToken)
    {
        zone.Delete(key);
        return Task.FromResult<string?>(null);
    }

    public Task<AcmeStorageRead> GetAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult(AcmeStorageRead.Found(zone.Get(key)));

    public Task<AcmeStorageList> ListAsync(string? prefix, CancellationToken cancellationToken)
    {
        var keys = zone.Keys();
        return Task.FromResult(AcmeStorageList.Of(prefix is null ? keys : [.. keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal))]));
    }
}
