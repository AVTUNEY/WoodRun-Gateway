using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeTransport(AcmeHttp http, RSA? accountKey)
{
    private const string JoseContentType = "application/jose+json";
    private const string JsonContentType = "application/json";
    private const string ProblemContentType = "application/problem+json";
    private const string BadNonce = "urn:ietf:params:acme:error:badNonce";
    private const string ReplayNonce = "Replay-Nonce";

    private static readonly KeyValuePair<string, string>[] _joseHeaders = [new("Content-Type", JoseContentType)];

    public RSA? AccountKey { get; } = accountKey;

    public string? NonceUrl { get; set; }

    public string? AccountKid { get; set; }

    public bool EabRequired { get; set; }

    public string? EabKid { get; set; }

    public byte[]? EabHmacKey { get; set; }

    public AcmeHttp Http { get; } = http;

    public async Task<AcmePosted> PostAsync(string? url, JsonObject? payload, CancellationToken cancellationToken, string? nonce = null)
    {
        var (jws, error) = await JwsAsync(url, payload, nonce, cancellationToken);
        if (jws is null)
        {
            return AcmePosted.Failed(error);
        }

        var (reply, failure) = await Http.SendAsync(HttpMethod.Post, url!, jws, _joseHeaders, cancellationToken);
        if (reply is null)
        {
            return AcmePosted.Failed(failure);
        }

        var contentType = reply.ContentType ?? "";
        if (contentType.StartsWith(JsonContentType, StringComparison.Ordinal))
        {
            return new AcmePosted(AcmeJson.TryParse(reply.Body), reply.Body, reply, null);
        }

        if (!contentType.StartsWith(ProblemContentType, StringComparison.Ordinal))
        {
            return new AcmePosted(null, reply.Body, reply, null);
        }

        var problem = AcmeJson.TryParse(reply.Body);
        if (AcmeJson.Text(problem, "type") == BadNonce && reply.Header(ReplayNonce) is { } fresh)
        {
            return nonce is null
                ? await PostAsync(url, payload, cancellationToken, fresh)
                : AcmePosted.Failed("bad nonce: failed again, bailing out");
        }

        return AcmePosted.Failed(AcmeJson.Text(problem, "detail") ?? AcmeJson.Text(problem, "type"));
    }

    public async Task<(string? Nonce, string? Error)> NewNonceAsync(CancellationToken cancellationToken)
    {
        var (reply, error) = await Http.SendAsync(HttpMethod.Head, NonceUrl ?? "", null, [], cancellationToken);
        return reply is null ? (null, "failed to fetch new nonce: " + error) : (reply.Header(ReplayNonce), null);
    }

    private async Task<(string? Jws, string? Error)> JwsAsync(string? url, JsonObject? payload, string? nonce, CancellationToken cancellationToken)
    {
        if (AccountKey is null)
        {
            return (null, "account key does not specified");
        }

        if (url is null)
        {
            return (null, "url is not defined");
        }

        if (nonce is null)
        {
            var (fresh, error) = await NewNonceAsync(cancellationToken);
            if (error is not null)
            {
                return (null, "can't get new nonce from acme server: " + error);
            }

            nonce = fresh;
        }

        var header = new JsonObject { ["alg"] = "RS256" };
        if (nonce is not null)
        {
            header["nonce"] = nonce;
        }

        header["url"] = url;
        var identified = Identify(header, payload, url);
        return identified is null ? (AcmeJws.Sign(AccountKey, header, payload), null) : (null, identified);
    }

    private string? Identify(JsonObject header, JsonObject? payload, string url)
    {
        if (payload?["contact"] is not null)
        {
            var jwk = AcmeKeys.Jwk(AccountKey!);
            header["jwk"] = jwk;
            if (EabRequired)
            {
                payload["externalAccountBinding"] = AcmeJws.ExternalAccountBinding(EabHmacKey ?? [], EabKid, url, AcmeKeys.Jwk(AccountKey!));
            }

            return null;
        }

        if (AccountKid is null)
        {
            return "account_kid is not defined, provide via config or create account first";
        }

        header["kid"] = AccountKid;
        return null;
    }
}
