using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;

namespace WoodRun.Plugins.Traffic.ProxyCache;

public sealed class ProxyCacheAdmin(ProxyCacheDefinition definition)
{
    public ProxyCacheAdminResult PurgeAll(ConfigSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (HasProxyCache(snapshot))
        {
            definition.Store?.Flush();
        }

        return new ProxyCacheAdminResult(StatusCodes.Status204NoContent);
    }

    public ProxyCacheAdminResult Find(ConfigSnapshot snapshot, string key)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return HasProxyCache(snapshot) && definition.Store?.Fetch(key) is { } cached
            ? new ProxyCacheAdminResult(StatusCodes.Status200OK, ToJson(cached))
            : new ProxyCacheAdminResult(StatusCodes.Status404NotFound);
    }

    public ProxyCacheAdminResult Purge(ConfigSnapshot snapshot, string key)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!HasProxyCache(snapshot) || definition.Store?.Fetch(key) is null)
        {
            return new ProxyCacheAdminResult(StatusCodes.Status404NotFound);
        }

        definition.Store.Purge(key);
        return new ProxyCacheAdminResult(StatusCodes.Status204NoContent);
    }

    public ProxyCacheAdminResult FindForPlugin(ConfigSnapshot snapshot, string pluginId, string key)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Plugins.FindById(pluginId) is not { } plugin)
        {
            return new ProxyCacheAdminResult(StatusCodes.Status404NotFound);
        }

        if (plugin.Name != ProxyCacheSchema.Name)
        {
            return new ProxyCacheAdminResult(StatusCodes.Status500InternalServerError);
        }

        return definition.Store?.Fetch(key) is { } cached
            ? new ProxyCacheAdminResult(StatusCodes.Status200OK, ToJson(cached))
            : new ProxyCacheAdminResult(StatusCodes.Status404NotFound);
    }

    public ProxyCacheAdminResult PurgeForPlugin(ConfigSnapshot snapshot, string pluginId, string key)
    {
        var found = FindForPlugin(snapshot, pluginId, key);
        if (found.Status != StatusCodes.Status200OK)
        {
            return found;
        }

        definition.Store!.Purge(key);
        return new ProxyCacheAdminResult(StatusCodes.Status204NoContent);
    }

    private static bool HasProxyCache(ConfigSnapshot snapshot)
    {
        foreach (var plugin in snapshot.Plugins.Items)
        {
            if (plugin.Name == ProxyCacheSchema.Name)
            {
                return true;
            }
        }

        return false;
    }

    private static JsonObject ToJson(CachedResponse cached)
    {
        var json = new JsonObject
        {
            ["status"] = cached.Status,
            ["headers"] = Headers(cached.Headers),
            ["body"] = Encoding.UTF8.GetString(cached.Body),
            ["body_len"] = cached.Body.Length,
            ["timestamp"] = cached.Timestamp,
            ["ttl"] = cached.Ttl,
            ["version"] = cached.Version,
        };
        if (cached.RequestBody is { } requestBody)
        {
            json["req_body"] = Encoding.UTF8.GetString(requestBody);
        }

        return json;
    }

    private static JsonObject Headers(IReadOnlyList<KeyValuePair<string, string>> headers)
    {
        var json = new JsonObject();
        foreach (var (name, value) in headers)
        {
            switch (json[name])
            {
                case null:
                    json[name] = value;
                    break;
                case JsonArray values:
                    values.Add((JsonNode?)JsonValue.Create(value));
                    break;
                case var single:
                    json[name] = new JsonArray(single.GetValue<string>(), value);
                    break;
            }
        }

        return json;
    }
}
