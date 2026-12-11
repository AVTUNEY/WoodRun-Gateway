using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeVaultApi
{
    private const string DefaultPrefix = "/acme";
    private const double DefaultTimeout = 2000;

    private readonly string _baseUrl;
    private readonly AcmeHttp _http;
    private readonly List<KeyValuePair<string, string>> _headers = [];

    public AcmeVaultApi(AcmeVaultStorageConfig config, HttpMessageInvoker invoker)
    {
        var prefix = config.KvPath switch
        {
            null => DefaultPrefix,
            var configured when configured.StartsWith('/') => configured,
            var configured => "/" + configured,
        };
        var mountEnd = prefix.IndexOf('/', 1);
        var mount = mountEnd < 0 ? prefix : prefix[..mountEnd];
        var path = prefix[mount.Length..];
        MetadataUrl = "/v1" + mount + "/metadata" + path + "/";
        DataUrl = "/v1" + mount + "/data" + path + "/";
        var host = config.Host ?? "127.0.0.1";
        var port = (config.Port ?? 8200).ToString(CultureInfo.InvariantCulture);
        _baseUrl = (config.Https ? "https://" : "http://") + host + ":" + port;
        _http = new AcmeHttp(invoker, TimeSpan.FromMilliseconds(config.Timeout ?? DefaultTimeout));
        if (config.Https)
        {
            _headers.Add(new("Host", config.TlsServerName ?? host));
        }
    }

    public string MetadataUrl { get; }

    public string DataUrl { get; }

    public void UseToken(string? token)
    {
        if (token is not null)
        {
            _headers.Add(new("X-Vault-Token", token));
        }
    }

    public async Task<(JsonNode? Result, string? Error)> CallAsync(HttpMethod method, string uri, JsonNode? payload, CancellationToken cancellationToken)
    {
        var (reply, error) = await _http.SendAsync(method, _baseUrl + uri, payload is null ? null : AcmeJson.Encode(payload), _headers, cancellationToken);
        if (reply is null)
        {
            return (null, error);
        }

        if (reply.Status is 404 or 204)
        {
            return (null, null);
        }

        if (AcmeJson.TryParse(reply.Body) is not { } decoded)
        {
            return (null, "unable to decode response body: nilbody: " + reply.Body);
        }

        return decoded is JsonObject { } body && body["errors"] is { } errors ? (null, "errors from vault: " + errors.ToJsonString()) : (decoded, null);
    }
}
