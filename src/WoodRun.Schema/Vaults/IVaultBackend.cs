using System.Text.Json.Nodes;

namespace WoodRun.Schema.Vaults;

public interface IVaultBackend
{
    string Name { get; }

    JsonObject Configure(IReadOnlyDictionary<string, string> settings, JsonObject? baseConfig, IReadOnlyDictionary<string, string>? referenceConfig);

    string? Read(JsonObject config, string resource, int? version);
}
