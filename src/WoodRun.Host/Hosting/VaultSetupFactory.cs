using WoodRun.Configuration;
using WoodRun.Schema.Vaults;

namespace WoodRun.Host.Hosting;

internal static class VaultSetupFactory
{
    private const string VaultSettingPrefix = "vault_";

    public static VaultSetup Create(WoodRunConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var settings = configuration.Values
            .Where(static entry => entry.Key.StartsWith(VaultSettingPrefix, StringComparison.Ordinal) && entry.Value is StringValue)
            .ToDictionary(static entry => entry.Key, static entry => ((StringValue)entry.Value).Value, StringComparer.Ordinal);
        return VaultSetup.ForProcess(configuration.LoadedVaults, settings);
    }
}
