namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeStorageFactory
{
    public static async Task<AcmeStorageCreation> CreateAsync(AcmeConfig config, AcmeContext context, CancellationToken cancellationToken)
    {
        if (config.Storage is not { } storage)
        {
            return new(null, "storage is nil");
        }

        var runtime = context.Runtime;
        var settings = config.StorageConfig;
        return storage switch
        {
            AcmeSchema.ShmStorage when settings.Shm is { } shm => Shm(shm, runtime),
            AcmeSchema.WoodRunStorage when settings.Woodrun is not null => new(new AcmeWoodRunStorage(runtime.Services.Storage, context.Snapshot), null),
            AcmeSchema.RedisStorage when settings.Redis is { } redis => new(new AcmeRedisStorage(AcmeRedisOptions.Adapt(redis), runtime.Logger), null),
            AcmeSchema.ConsulStorage when settings.Consul is { } consul => new(new AcmeConsulStorage(consul, runtime.Http(verify: true), runtime.Time), null),
            AcmeSchema.VaultStorage when settings.Vault is { } vault => await VaultAsync(vault, runtime, cancellationToken),
            _ => new(null, storage + " is not defined in plugin storage config"),
        };
    }

    private static AcmeStorageCreation Shm(AcmeShmStorageConfig shm, AcmeRuntime runtime) =>
        shm.ShmName is { } name
            ? new(new AcmeShmStorage(runtime.Zone(name)), null)
            : new(null, "conf.shm_name must be provided");

    private static async Task<AcmeStorageCreation> VaultAsync(AcmeVaultStorageConfig vault, AcmeRuntime runtime, CancellationToken cancellationToken)
    {
        var api = new AcmeVaultApi(vault, runtime.Http(verify: !vault.Https || vault.TlsVerify));
        var (token, error) = await AcmeVaultLogin.TokenAsync(vault, api, cancellationToken);
        if (error is not null)
        {
            return new(null, error);
        }

        api.UseToken(token);
        return new(new AcmeVaultStorage(api), null);
    }
}
