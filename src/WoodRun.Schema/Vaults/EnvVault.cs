using System.Collections;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Schema.Vaults;

public sealed partial class EnvVault(IReadOnlyDictionary<string, string> environment) : IVaultBackend
{
    public const string VaultName = "env";

    private const string PrefixField = "prefix";
    private const string PrefixSetting = "vault_env_prefix";
    private const string PreviousSuffix = "_PREVIOUS";
    private const int PreviousVersion = 2;

    public string Name => VaultName;

    public static EnvVault FromProcess()
    {
        var variables = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            variables[(string)entry.Key] = entry.Value as string ?? "";
        }

        return new EnvVault(variables);
    }

    public JsonObject Configure(IReadOnlyDictionary<string, string> settings, JsonObject? baseConfig, IReadOnlyDictionary<string, string>? referenceConfig)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var prefix = referenceConfig?.GetValueOrDefault(PrefixField)
            ?? (baseConfig?[PrefixField] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null)
            ?? settings.GetValueOrDefault(PrefixSetting);
        return prefix is not null && ValidPrefix().IsMatch(prefix) ? new JsonObject { [PrefixField] = prefix } : [];
    }

    public string? Read(JsonObject config, string resource, int? version)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(resource);
        var prefix = config[PrefixField] is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
        var name = (prefix + resource).Replace('-', '_').ToUpperInvariant();
        if (version == PreviousVersion)
        {
            name += PreviousSuffix;
        }

        return environment.GetValueOrDefault(name);
    }

    [GeneratedRegex("^[A-Za-z_-][A-Za-z0-9_-]*$")]
    private static partial Regex ValidPrefix();
}
