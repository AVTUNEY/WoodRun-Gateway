namespace WoodRun.Schema.Vaults;

public sealed record VaultSetup(IReadOnlyDictionary<string, IVaultBackend> Backends, IReadOnlyDictionary<string, string> Settings)
{
    public static VaultSetup None { get; } = new(new Dictionary<string, IVaultBackend>(), new Dictionary<string, string>());

    public static VaultSetup ForProcess(IEnumerable<string> loadedVaults, IReadOnlyDictionary<string, string> settings)
    {
        ArgumentNullException.ThrowIfNull(loadedVaults);
        var backends = loadedVaults.Contains(EnvVault.VaultName, StringComparer.Ordinal)
            ? new Dictionary<string, IVaultBackend>(StringComparer.Ordinal) { [EnvVault.VaultName] = EnvVault.FromProcess() }
            : new Dictionary<string, IVaultBackend>(StringComparer.Ordinal);
        return new VaultSetup(backends, settings);
    }
}
