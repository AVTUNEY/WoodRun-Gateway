using System.Collections.Frozen;
using System.Text;
using System.Text.Json;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal sealed class HmacAuthCredentials
{
    private readonly FrozenDictionary<string, HmacAuthCredential> _byUsername;

    private HmacAuthCredentials(FrozenDictionary<string, HmacAuthCredential> byUsername) => _byUsername = byUsername;

    public static HmacAuthCredentials Build(ConfigSnapshot snapshot)
    {
        var credentials = new Dictionary<string, HmacAuthCredential>(StringComparer.Ordinal);
        foreach (var row in (snapshot.FindTable(HmacAuthCredentialsSchema.Name) as EntityTable<UntypedEntity>)?.JsonRows ?? [])
        {
            if (Text(row, HmacAuthCredentialsSchema.UsernameField) is { } username && Text(row, "id") is { } id)
            {
                var consumer = row.TryGetProperty("consumer", out var reference) && reference.ValueKind == JsonValueKind.Object ? Text(reference, "id") : null;
                var secret = Encoding.UTF8.GetBytes(Text(row, HmacAuthCredentialsSchema.SecretField) ?? "");
                credentials.TryAdd(username, new HmacAuthCredential(new Credential(id, consumer, row), username, secret));
            }
        }

        return new HmacAuthCredentials(credentials.ToFrozenDictionary(StringComparer.Ordinal));
    }

    public HmacAuthCredential? Find(string username) => _byUsername.GetValueOrDefault(username);

    private static string? Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
