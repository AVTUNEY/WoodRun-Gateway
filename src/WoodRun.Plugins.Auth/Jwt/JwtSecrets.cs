using System.Collections.Frozen;
using System.Text.Json;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Jwt;

internal sealed class JwtSecrets
{
    private readonly FrozenDictionary<string, JwtSecret> _byKey;

    private JwtSecrets(FrozenDictionary<string, JwtSecret> byKey) => _byKey = byKey;

    public static JwtSecrets Build(ConfigSnapshot snapshot)
    {
        var secrets = new Dictionary<string, JwtSecret>(StringComparer.Ordinal);
        foreach (var row in (snapshot.FindTable(JwtSecretsSchema.Name) as EntityTable<UntypedEntity>)?.JsonRows ?? [])
        {
            if (Text(row, JwtSecretsSchema.KeyField) is { } key && Text(row, "id") is { } id)
            {
                var consumer = row.TryGetProperty("consumer", out var reference) && reference.ValueKind == JsonValueKind.Object ? Text(reference, "id") : null;
                var credential = new Credential(id, consumer, row);
                secrets.TryAdd(key, new JwtSecret(credential, key, Text(row, "algorithm") ?? "HS256", Text(row, "secret"), Text(row, "rsa_public_key")));
            }
        }

        return new JwtSecrets(secrets.ToFrozenDictionary(StringComparer.Ordinal));
    }

    public JwtSecret? Find(string key) => _byKey.GetValueOrDefault(key);

    private static string? Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
