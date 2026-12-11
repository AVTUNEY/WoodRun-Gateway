using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Schema.Vaults;

public sealed class VaultResolver(VaultSetup setup, IReadOnlyDictionary<string, JsonObject> vaultsByPrefix)
{
    private const string NameField = "name";
    private const string ConfigField = "config";

    private readonly Dictionary<string, (string? Value, string? Error)> _cache = new(StringComparer.Ordinal);

    public static VaultResolver WithoutEntities(VaultSetup setup) => new(setup, new Dictionary<string, JsonObject>());

    public static VaultResolver For(VaultSetup setup, IEnumerable<JsonObject> vaultEntities)
    {
        ArgumentNullException.ThrowIfNull(vaultEntities);
        var byPrefix = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var vault in vaultEntities)
        {
            if (vault["prefix"] is JsonValue prefix && prefix.TryGetValue<string>(out var text))
            {
                byPrefix[text] = vault;
            }
        }

        return new VaultResolver(setup, byPrefix);
    }

    public (string? Value, string? Error) Resolve(string reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (!_cache.TryGetValue(reference, out var result))
        {
            result = Lookup(reference);
            _cache[reference] = result;
        }

        return result;
    }

    private (string? Value, string? Error) Lookup(string reference)
    {
        var (parsed, error) = VaultReferenceParser.Parse(reference);
        if (parsed is null)
        {
            return (null, error);
        }

        var (backend, baseConfig, lookupError) = Backend(parsed.Name);
        if (backend is null)
        {
            return (null, lookupError);
        }

        var config = backend.Configure(setup.Settings, baseConfig, parsed.Config);
        var value = backend.Read(config, parsed.Resource, parsed.Version);
        if (value is null)
        {
            return (null, "could not get value from external vault (no value found)");
        }

        return parsed.Key is { } key ? Field(value, key) : (value, null);
    }

    private (IVaultBackend? Backend, JsonObject? BaseConfig, string? Error) Backend(string nameOrPrefix)
    {
        if (setup.Backends.TryGetValue(nameOrPrefix, out var named))
        {
            return (named, null, null);
        }

        if (!vaultsByPrefix.TryGetValue(nameOrPrefix, out var vault))
        {
            return (null, null, $"could not find vault ({nameOrPrefix})");
        }

        var name = vault[NameField] is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
        return setup.Backends.TryGetValue(name, out var backend)
            ? (backend, vault[ConfigField] as JsonObject, null)
            : (null, null, $"could not find vault ({name})");
    }

    private static (string? Value, string? Error) Field(string json, string key)
    {
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(json);
        }
        catch (JsonException exception)
        {
            return (null, $"could not get subfield value: unable to json decode value ({json}): {exception.Message}");
        }

        if (parsed is not JsonObject secrets)
        {
            return (null, $"could not get subfield value: unable to json decode value ({json})");
        }

        return secrets[key] switch
        {
            null => (null, $"could not get subfield value: subfield {key} not found in JSON secret"),
            JsonValue value when value.TryGetValue<string>(out var text) => (text, null),
            var other => (null, $"could not get subfield value: unexpected {LuaTypeName(other)} value in JSON secret for subfield {key}"),
        };
    }

    private static string LuaTypeName(JsonNode node) => node.GetValueKind() switch
    {
        JsonValueKind.Number => "number",
        JsonValueKind.True or JsonValueKind.False => "boolean",
        _ => "table",
    };
}
