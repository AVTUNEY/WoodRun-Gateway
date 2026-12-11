using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeVaultStorage(AcmeVaultApi api) : IAcmeStorage
{
    private const string Exists = "exists";
    private const string Note = "managed by lua-resty-acme";

    public async Task<string?> AddAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        var (existing, error) = await ReadAsync(key, cancellationToken);
        if (error is not null)
        {
            return "error reading key " + error;
        }

        if (AcmeJson.Field(existing, "data") is not null)
        {
            return Exists;
        }

        var revision = existing is null ? (long?)null : (AcmeJson.Field(AcmeJson.Field(existing, "metadata"), "version") as JsonValue)?.GetValue<long>() ?? 0;
        return await SetCasAsync(key, value, revision, ttl, cancellationToken);
    }

    public Task<string?> SetAsync(string key, string value, double? ttl, CancellationToken cancellationToken) =>
        SetCasAsync(key, value, null, ttl, cancellationToken);

    public async Task<string?> DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var (_, error) = await api.CallAsync(HttpMethod.Delete, api.MetadataUrl + AcmeKeyPaths.Escape(key), null, cancellationToken);
        return error is null ? null : "delete key failed";
    }

    public async Task<AcmeStorageRead> GetAsync(string key, CancellationToken cancellationToken)
    {
        var (found, error) = await ReadAsync(key, cancellationToken);
        return error is not null ? AcmeStorageRead.Failed(error) : AcmeStorageRead.Found(AcmeJson.Text(AcmeJson.Field(found, "data"), "value"));
    }

    public async Task<AcmeStorageList> ListAsync(string? prefix, CancellationToken cancellationToken)
    {
        var (result, error) = await api.CallAsync(new HttpMethod("LIST"), api.MetadataUrl, null, cancellationToken);
        return error is not null ? AcmeStorageList.Failed(error) : AcmeStorageList.Of(AcmeKeyPaths.LastSegments(AcmeJson.Field(AcmeJson.Field(result, "data"), "keys") as JsonArray, prefix));
    }

    private async Task<(JsonNode? Data, string? Error)> ReadAsync(string key, CancellationToken cancellationToken)
    {
        var (result, error) = await api.CallAsync(HttpMethod.Get, api.DataUrl + AcmeKeyPaths.Escape(key), null, cancellationToken);
        if (error is not null)
        {
            return (null, error);
        }

        var data = AcmeJson.Field(result, "data");
        return AcmeJson.Text(AcmeJson.Field(data, "data"), "value") is null ? (null, null) : (data, null);
    }

    private async Task<string?> SetCasAsync(string key, string value, long? cas, double? ttl, CancellationToken cancellationToken)
    {
        var name = AcmeKeyPaths.Escape(key);
        if (ttl is { } seconds)
        {
            var milliseconds = (long)((seconds is > 0 and < 1 ? 1 : seconds) * 1000);
            var metadata = new JsonObject { ["delete_version_after"] = milliseconds.ToString(CultureInfo.InvariantCulture) + "ms" };
            var (_, metadataError) = await api.CallAsync(HttpMethod.Post, api.MetadataUrl + name, metadata, cancellationToken);
            if (metadataError is not null)
            {
                return metadataError;
            }
        }

        var payload = new JsonObject { ["data"] = new JsonObject { ["value"] = value, ["note"] = Note } };
        if (cas is { } revision)
        {
            payload["options"] = new JsonObject { ["cas"] = revision };
        }

        var (result, error) = await api.CallAsync(HttpMethod.Post, api.DataUrl + name, payload, cancellationToken);
        return result is null || error is not null ? error ?? "set key failed" : null;
    }
}
