using WoodRun.Core.Snapshots;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeContext(AcmeRuntime Runtime, ConfigSnapshot Snapshot)
{
    public long Now => Runtime.Now;

    public Task<AcmeStorageCreation> StorageAsync(AcmeConfig config, CancellationToken cancellationToken) =>
        AcmeStorageFactory.CreateAsync(config, this, cancellationToken);
}
