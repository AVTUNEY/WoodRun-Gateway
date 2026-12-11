namespace WoodRun.Plugins.Traffic.Acme;

internal interface IAcmeStorage
{
    Task<string?> AddAsync(string key, string value, double? ttl, CancellationToken cancellationToken);

    Task<string?> SetAsync(string key, string value, double? ttl, CancellationToken cancellationToken);

    Task<string?> DeleteAsync(string key, CancellationToken cancellationToken);

    Task<AcmeStorageRead> GetAsync(string key, CancellationToken cancellationToken);

    Task<AcmeStorageList> ListAsync(string? prefix, CancellationToken cancellationToken);
}
