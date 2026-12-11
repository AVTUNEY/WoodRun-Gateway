using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

public static class ConfigCache
{
    public const string FileName = "woodrun-cluster-config.json.gz";

    public static async Task SaveAsync(string prefix, ConfigUpdate update, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);
        var message = new JsonObject
        {
            ["config_table"] = update.Config.DeepClone(),
            [ClusterProtocol.ConfigHashField] = update.Hash,
            ["hashes"] = new JsonObject(update.Hashes.Select(static hash => KeyValuePair.Create(hash.Key, (JsonNode?)JsonValue.Create(hash.Value)))),
        };
        var path = Path.Combine(prefix, FileName);
        var temporary = path + ".tmp";
        await File.WriteAllBytesAsync(temporary, ClusterProtocol.Encode(message), cancellationToken);
        File.Move(temporary, path, overwrite: true);
    }

    public static ConfigUpdate? Load(string prefix)
    {
        var path = Path.Combine(prefix, FileName);
        if (!File.Exists(path) || ClusterProtocol.Decode(File.ReadAllBytes(path)) is not { } message || message["config_table"] is not JsonObject config)
        {
            return null;
        }

        var hashes = (message["hashes"] as JsonObject ?? []).ToDictionary(static entry => entry.Key, static entry => entry.Value?.ToString() ?? "", StringComparer.Ordinal);
        return new ConfigUpdate(config, message[ClusterProtocol.ConfigHashField]?.ToString() ?? Hashing.ConfigHash.Empty, hashes);
    }
}
