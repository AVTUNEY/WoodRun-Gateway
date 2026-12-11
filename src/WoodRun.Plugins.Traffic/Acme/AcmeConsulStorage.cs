using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeConsulStorage : IAcmeStorage
{
    private const string Exists = "exists";
    private const string DefaultPrefix = "/acme";
    private const double DefaultTimeout = 2000;

    private readonly string _baseUrl;
    private readonly AcmeHttp _http;
    private readonly TimeProvider _time;
    private readonly IReadOnlyList<KeyValuePair<string, string>> _headers;

    public AcmeConsulStorage(AcmeConsulStorageConfig config, HttpMessageInvoker invoker, TimeProvider time)
    {
        var prefix = config.KvPath switch
        {
            null => DefaultPrefix,
            var path when path.StartsWith('/') => path,
            var path => "/" + path,
        };
        var port = config.Port?.ToString(CultureInfo.InvariantCulture) ?? "8500";
        _baseUrl = (config.Https ? "https://" : "http://") + (config.Host ?? "127.0.0.1") + ":" + port + "/v1/kv" + prefix + "/";
        _http = new AcmeHttp(invoker, TimeSpan.FromMilliseconds(config.Timeout ?? DefaultTimeout));
        _time = time;
        _headers = config.Token is { } token ? [new("X-Consul-Token", token)] : [];
    }

    public async Task<string?> AddAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        var existing = await GetAsync(key, cancellationToken);
        if (existing.Error is { } error)
        {
            return "error reading key " + error;
        }

        return existing.Value is not null ? Exists : await SetCasAsync(key, value, 0, ttl, cancellationToken);
    }

    public Task<string?> SetAsync(string key, string value, double? ttl, CancellationToken cancellationToken) =>
        SetCasAsync(key, value, null, ttl, cancellationToken);

    public Task<string?> DeleteAsync(string key, CancellationToken cancellationToken) => DeleteAsync(key, null, cancellationToken);

    public async Task<AcmeStorageRead> GetAsync(string key, CancellationToken cancellationToken)
    {
        var (result, error) = await ApiAsync(HttpMethod.Get, AcmeKeyPaths.Escape(key), null, cancellationToken);
        if (error is not null)
        {
            return AcmeStorageRead.Failed(error);
        }

        if (result is not JsonArray { Count: > 0 } entries || entries[0] is not JsonObject entry || entry["Value"] is null)
        {
            return AcmeStorageRead.Missing;
        }

        if (entry["Flags"] is JsonValue flags && flags.TryGetValue<double>(out var expiresAt) && expiresAt > 0 && expiresAt < Now())
        {
            var deleted = await DeleteAsync(key, entry["ModifyIndex"]?.GetValue<long>(), cancellationToken);
            return deleted is null ? AcmeStorageRead.Missing : AcmeStorageRead.Failed("error cleanup expired key " + deleted);
        }

        return AcmeStorageRead.Found(Encoding.UTF8.GetString(Convert.FromBase64String(entry["Value"]!.GetValue<string>())));
    }

    public async Task<AcmeStorageList> ListAsync(string? prefix, CancellationToken cancellationToken)
    {
        var (result, error) = await ApiAsync(HttpMethod.Get, "?keys", null, cancellationToken);
        if (error is not null)
        {
            return AcmeStorageList.Failed(error);
        }

        return AcmeStorageList.Of(AcmeKeyPaths.LastSegments(result as JsonArray, prefix));
    }

    private async Task<string?> SetCasAsync(string key, string value, long? cas, double? ttl, CancellationToken cancellationToken)
    {
        var parameters = new List<string>();
        if (ttl is { } seconds)
        {
            parameters.Add("flags=" + ((long)(Now() + (seconds * 1000))).ToString(CultureInfo.InvariantCulture));
        }

        if (cas is { } index)
        {
            parameters.Add("cas=" + index.ToString(CultureInfo.InvariantCulture));
        }

        var uri = AcmeKeyPaths.Escape(key) + (parameters.Count > 0 ? "?" + string.Join('&', parameters) : "");
        var (result, error) = await ApiAsync(HttpMethod.Put, uri, value, cancellationToken);
        return AcmeJson.IsFalsy(result) || error is not null ? error ?? "consul returned false" : null;
    }

    private async Task<string?> DeleteAsync(string key, long? cas, CancellationToken cancellationToken)
    {
        var uri = AcmeKeyPaths.Escape(key) + (cas is { } index ? "?cas=" + index.ToString(CultureInfo.InvariantCulture) : "");
        var (result, error) = await ApiAsync(HttpMethod.Delete, uri, null, cancellationToken);
        return AcmeJson.IsFalsy(result) || error is not null ? error ?? "delete key failed" : null;
    }

    private async Task<(JsonNode? Result, string? Error)> ApiAsync(HttpMethod method, string uri, string? payload, CancellationToken cancellationToken)
    {
        var (reply, error) = await _http.SendAsync(method, _baseUrl + uri, payload, _headers, cancellationToken);
        if (reply is null)
        {
            return (null, error);
        }

        if (reply.Status == 404)
        {
            return (null, null);
        }

        return AcmeJson.TryParse(reply.Body) is { } decoded ? (decoded, null) : (null, "unable to decode response body nil");
    }

    private double Now() => _time.GetUtcNow().ToUnixTimeMilliseconds();
}
