using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeClient
{
    private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(60);
    private static readonly string[] _requiredEndpoints = ["newNonce", "newAccount", "newOrder", "revokeCert"];

    private readonly AcmeClientOptions _options;
    private readonly AcmeTransport _transport;
    private readonly AcmeFinalizer _finalizer;
    private readonly string _thumbprint;
    private JsonObject _directory = [];
    private Func<string?, CancellationToken, Task<(string? Kid, string? HmacKey, string? Error)>>? _eabHandler;

    private AcmeClient(AcmeClientOptions options, AcmeTransport transport, string thumbprint, IAcmeStorage storage, AcmeRuntime runtime)
    {
        _options = options;
        _transport = transport;
        _thumbprint = thumbprint;
        _finalizer = new AcmeFinalizer(transport, runtime.Time, options.PreferredChain, runtime.Logger);
        Challenge = new AcmeHttpChallenge(storage);
    }

    public AcmeHttpChallenge Challenge { get; }

    public static (AcmeClient? Client, string? Error) Create(AcmeClientOptions options, IAcmeStorage storage, AcmeRuntime runtime)
    {
        if (AcmeKeys.Load(options.AccountKey) is not RSA key)
        {
            return (null, "failed to calculate thumbprint: could not extract account key parameters.");
        }

        var transport = new AcmeTransport(new AcmeHttp(runtime.Http(verify: true), _requestTimeout), key)
        {
            EabKid = options.EabKid,
            EabHmacKey = AcmeBase64Url.Decode(options.EabHmacKey),
        };
        return (new AcmeClient(options, transport, AcmeKeys.Thumbprint(key), storage, runtime), null);
    }

    public async Task<string?> InitAsync(CancellationToken cancellationToken)
    {
        var (reply, error) = await _transport.Http.SendAsync(HttpMethod.Get, _options.ApiUri, null, [], cancellationToken);
        if (reply is null)
        {
            return "acme directory request failed: " + error;
        }

        var contentType = reply.ContentType;
        if (reply.Status != 200 || contentType?.Contains("application/json", StringComparison.Ordinal) != true)
        {
            return string.Create(CultureInfo.InvariantCulture, $"acme directory listing failed: status code {reply.Status}, content-type {contentType ?? "nil"}");
        }

        if (AcmeJson.TryParse(reply.Body) is not JsonObject directory)
        {
            return "acme directory listing response malformed";
        }

        _directory = directory;
        if (Array.Exists(_requiredEndpoints, endpoint => AcmeJson.Text(directory, endpoint) is null))
        {
            return "acme directory endpoint is missing at least one of newNonce, newAccount, newOrder or revokeCert endpoint";
        }

        _transport.NonceUrl = AcmeJson.Text(directory, "newNonce");
        return ExternalAccountRequirement(directory);
    }

    public async Task<(string? Kid, string? Error)> NewAccountAsync(CancellationToken cancellationToken)
    {
        if (_transport.AccountKid is { } existing)
        {
            return (existing, null);
        }

        var payload = new JsonObject { ["termsOfServiceAgreed"] = true };
        if (_options.AccountEmail is { } email)
        {
            payload["contact"] = new JsonArray("mailto:" + email);
        }

        if (_transport.EabRequired && (_transport.EabKid is null || _transport.EabHmacKey is null))
        {
            if (await RegisterExternalAccountAsync(cancellationToken) is { } failure)
            {
                return (null, failure);
            }
        }

        var created = await _transport.PostAsync(AcmeJson.Text(_directory, "newAccount"), payload, cancellationToken);
        if (created.Error is not null)
        {
            return (null, "failed to create account: " + created.Error);
        }

        _transport.AccountKid = created.Header("Location");
        return (_transport.AccountKid, null);
    }

    public async Task<(string? Certificate, string? Error)> OrderCertificateAsync(string domainKey, IReadOnlyList<string> domains, CancellationToken cancellationToken)
    {
        var identifiers = new JsonArray([.. domains.Select(static domain => (JsonNode)new JsonObject { ["type"] = "dns", ["value"] = domain })]);
        var order = await _transport.PostAsync(AcmeJson.Text(_directory, "newOrder"), new JsonObject { ["identifiers"] = identifiers }, cancellationToken);
        if (order.Error is not null)
        {
            return (null, "failed to create new order: " + order.Error);
        }

        var (registered, failure) = await StartChallengesAsync(AcmeJson.Field(order.Json, "authorizations") as JsonArray ?? [], cancellationToken);
        if (failure is not null)
        {
            return (null, failure);
        }

        var orderUrl = order.Header("Location");
        var (_, error) = await _finalizer.WatchOrderStatusAsync(orderUrl, "ready", cancellationToken);
        if (error is not null)
        {
            return (null, "error checking challenge: " + error);
        }

        var (certificate, finalizeError) = await FinalizeAsync(order.Field("finalize"), orderUrl, domainKey, domains, cancellationToken);
        if (finalizeError is not null)
        {
            return (null, finalizeError);
        }

        foreach (var token in registered)
        {
            await Challenge.CleanupAsync(token, cancellationToken);
        }

        return (certificate, null);
    }

    private async Task<(string? Certificate, string? Error)> FinalizeAsync(string? finalizeUrl, string? orderUrl, string domainKey, IReadOnlyList<string> domains, CancellationToken cancellationToken)
    {
        using var key = AcmeKeys.Load(domainKey);
        if (key is null)
        {
            return (null, "failed to load domain pkey: unable to parse key");
        }

        var (csr, error) = AcmeCsr.Create(key, domains);
        return csr is null ? (null, "failed to create csr: " + error) : await _finalizer.FinalizeAsync(finalizeUrl, orderUrl, csr, cancellationToken);
    }

    private async Task<(List<string> Registered, string? Error)> StartChallengesAsync(JsonArray authorizations, CancellationToken cancellationToken)
    {
        var registered = new List<string>();
        var hasValid = false;
        foreach (var authorization in authorizations)
        {
            var fetched = await _transport.PostAsync(AcmeJson.String(authorization), null, cancellationToken);
            if (fetched.Error is not null)
            {
                return (registered, "failed to fetch authz: " + fetched.Error);
            }

            foreach (var challenge in AcmeJson.Field(fetched.Json, "challenges") as JsonArray ?? [])
            {
                var (valid, error) = await StartChallengeAsync(challenge, registered, cancellationToken);
                hasValid |= valid;
                if (error is not null)
                {
                    return (registered, error);
                }
            }
        }

        return registered.Count == 0 && !hasValid ? (registered, "no challenge is registered and no challenge is valid") : (registered, null);
    }

    private async Task<(bool Valid, string? Error)> StartChallengeAsync(JsonNode? challenge, List<string> registered, CancellationToken cancellationToken)
    {
        var status = AcmeJson.Text(challenge, "status");
        if (status != "pending")
        {
            return (status == "valid", null);
        }

        if (AcmeJson.Text(challenge, "type") != AcmeHttpChallenge.Type || AcmeJson.Text(challenge, "token") is not { } token)
        {
            return (false, null);
        }

        if (await Challenge.RegisterAsync(token, token + "." + _thumbprint, cancellationToken) is { } error)
        {
            return (false, "error registering challenge: " + error);
        }

        registered.Add(token);
        while (_options.ChallengeStart is { } wait && !await wait(cancellationToken))
        {
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        var started = await _transport.PostAsync(AcmeJson.Text(challenge, "url"), [], cancellationToken);
        return started.Error is null ? (false, null) : (false, "error start challenge check: " + started.Error);
    }

    private string? ExternalAccountRequirement(JsonObject directory)
    {
        var meta = AcmeJson.Field(directory, "meta");
        if (AcmeJson.IsFalsy(AcmeJson.Field(meta, "externalAccountRequired")))
        {
            return null;
        }

        _transport.EabRequired = true;
        if (_eabHandler is not null || (_transport.EabKid is not null && _transport.EabHmacKey is not null))
        {
            return null;
        }

        if (AcmeJson.Text(meta, "website") is { } website && AcmeEab.ForWebsite(website, _transport.Http) is { } handler)
        {
            _eabHandler = handler;
            return null;
        }

        return "CA requires external account binding, either define a eab_handler to automatically register account, or define eab_kid and eab_hmac_key for existing account";
    }

    private async Task<string?> RegisterExternalAccountAsync(CancellationToken cancellationToken)
    {
        if (_eabHandler is null)
        {
            return "eab_handler undefined while EAB is required by CA";
        }

        var (kid, hmacKey, error) = await _eabHandler(_options.AccountEmail, cancellationToken);
        if (error is not null)
        {
            return "eab_handler returned an error: " + error;
        }

        _transport.EabKid = kid;
        _transport.EabHmacKey = AcmeBase64Url.Decode(hmacKey);
        return null;
    }
}
