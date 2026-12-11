using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeHandlers(AcmeFakeSettings settings) : IDisposable
{
    private const string Unauthorized = "urn:ietf:params:acme:error:unauthorized";
    private const string PemChain = "application/pem-certificate-chain";

    private readonly HttpClient _validator = new();

    public AcmeFakeLedger Ledger { get; } = new();

    public AcmeFakeAuthority Authority { get; } = new();

    public AcmeFakeSettings Settings { get; } = settings;

    public string Origin { get; set; } = "";

    public JsonObject Directory()
    {
        var directory = new JsonObject
        {
            ["newNonce"] = Origin + "/nonce",
            ["newAccount"] = Origin + "/account",
            ["newOrder"] = Origin + "/new-order",
            ["revokeCert"] = Origin + "/revoke",
            ["keyChange"] = Origin + "/key-change",
        };
        if (Settings.ExternalAccountRequired)
        {
            directory["meta"] = new JsonObject { ["externalAccountRequired"] = true, ["website"] = "https://ca.example.test" };
        }

        return directory;
    }

    public async Task<AcmeFakeReply> DispatchAsync(string path, JsonObject header, JsonObject jws)
    {
        if (path == "/account")
        {
            return NewAccount(header, jws);
        }

        var account = header["kid"]?.GetValue<string>() ?? "";
        if (!Ledger.Accounts.TryGetValue(account, out var jwk) || !Verify(jws, jwk))
        {
            return AcmeFakeReply.Problem(Unauthorized, "unknown account or bad signature");
        }

        var segments = path.Trim('/').Split('/');
        var id = segments.Length > 1 && int.TryParse(segments[1], out var parsed) ? parsed : 0;
        return segments[0] switch
        {
            "new-order" => NewOrder(account, AcmeFakeJws.Payload(jws)!),
            "authz" => AcmeFakeReply.Json(200, AuthorizationJson(Ledger.Authorizations[id])),
            "chall" => await ValidateAsync(Ledger.Authorizations[id], jwk),
            "order" => AcmeFakeReply.Json(200, OrderJson(Ledger.Orders[id])),
            "finalize" => Finalize(Ledger.Orders[id], AcmeFakeJws.Payload(jws)!),
            "cert" => Certificate(Ledger.Orders[id], alternate: segments.Length > 2),
            _ => AcmeFakeReply.Problem("urn:ietf:params:acme:error:malformed", "unknown resource"),
        };
    }

    public void Dispose()
    {
        _validator.Dispose();
        Authority.Dispose();
    }

    private AcmeFakeReply NewAccount(JsonObject header, JsonObject jws)
    {
        if (header["jwk"] is not { } jwk || !Verify(jws, jwk))
        {
            return AcmeFakeReply.Problem("urn:ietf:params:acme:error:malformed", "newAccount requires a valid jwk signature");
        }

        var payload = AcmeFakeJws.Payload(jws)!.AsObject();
        Ledger.AccountPayloads.Enqueue(payload);
        if (Settings.ExternalAccountRequired && !HasValidBinding(payload, jwk))
        {
            return AcmeFakeReply.Problem("urn:ietf:params:acme:error:externalAccountRequired", "external account binding is required");
        }

        var existing = Ledger.AccountFor(jwk);
        var account = existing ?? Origin + "/acct/" + Ledger.NextId();
        Ledger.Accounts[account] = jwk.DeepClone();
        return AcmeFakeReply.Json(existing is null ? 201 : 200, new JsonObject { ["status"] = "valid" }, new KeyValuePair<string, string>("Location", account));
    }

    private bool HasValidBinding(JsonObject payload, JsonNode jwk)
    {
        if (payload["externalAccountBinding"] is not JsonObject binding)
        {
            return false;
        }

        var bindingHeader = AcmeFakeJws.Header(binding);
        return bindingHeader["kid"]?.GetValue<string>() == Settings.EabKid
            && AcmeFakeJws.Payload(binding)?.ToJsonString() == jwk.ToJsonString()
            && AcmeFakeJws.VerifyHmac(binding, Settings.EabKey);
    }

    private AcmeFakeReply NewOrder(string account, JsonNode payload)
    {
        var domains = payload["identifiers"]!.AsArray().Select(static identifier => identifier!["value"]!.GetValue<string>()).ToList();
        var authorizations = domains.Select(domain =>
        {
            var authorization = new AcmeFakeAuthorization(Ledger.NextId(), domain, Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(24)));
            Ledger.Authorizations[authorization.Id] = authorization;
            return authorization.Id;
        }).ToList();
        var order = new AcmeFakeOrder(Ledger.NextId(), account, domains, authorizations);
        Ledger.Orders[order.Id] = order;
        return AcmeFakeReply.Json(201, OrderJson(order), new KeyValuePair<string, string>("Location", Origin + "/order/" + order.Id));
    }

    private async Task<AcmeFakeReply> ValidateAsync(AcmeFakeAuthorization authorization, JsonNode jwk)
    {
        var expected = authorization.Token + "." + AcmeFakeJws.Thumbprint(jwk);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Settings.ValidationTarget!, "/.well-known/acme-challenge/" + authorization.Token));
        request.Headers.Host = authorization.Domain;
        using var response = await _validator.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        var valid = response.IsSuccessStatusCode && body.TrimEnd() == expected;
        authorization.Status = valid ? "valid" : "invalid";
        authorization.Error = valid ? null : "unexpected response " + (int)response.StatusCode + " " + body.TrimEnd();
        Ledger.Validations.Enqueue(authorization.Domain + " " + authorization.Status + " " + body);
        return AcmeFakeReply.Json(200, ChallengeJson(authorization));
    }

    private AcmeFakeReply Finalize(AcmeFakeOrder order, JsonNode payload)
    {
        if (Status(order) != "ready")
        {
            return AcmeFakeReply.Problem("urn:ietf:params:acme:error:orderNotReady", "order is not ready", 403);
        }

        (order.Chain, order.AlternateChain) = Authority.Issue(Base64Url.DecodeFromChars(payload["csr"]!.GetValue<string>()));
        order.Status = "valid";
        return AcmeFakeReply.Json(200, OrderJson(order));
    }

    private AcmeFakeReply Certificate(AcmeFakeOrder order, bool alternate) => alternate
        ? new AcmeFakeReply(200, PemChain, order.AlternateChain!, [])
        : new AcmeFakeReply(200, PemChain, order.Chain!, [new("Link", "<" + Origin + "/cert/" + order.Id + "/1>;rel=\"alternate\"")]);

    private string Status(AcmeFakeOrder order)
    {
        var statuses = order.Authorizations.Select(id => Ledger.Authorizations[id].Status).ToList();
        if (order.Status == "pending" && statuses.Contains("invalid"))
        {
            order.Status = "invalid";
        }
        else if (order.Status == "pending" && statuses.All(static status => status == "valid"))
        {
            order.Status = "ready";
        }

        return order.Status;
    }

    private JsonObject OrderJson(AcmeFakeOrder order)
    {
        var json = new JsonObject
        {
            ["status"] = Status(order),
            ["identifiers"] = new JsonArray([.. order.Domains.Select(static domain => (JsonNode)new JsonObject { ["type"] = "dns", ["value"] = domain })]),
            ["authorizations"] = new JsonArray([.. order.Authorizations.Select(id => (JsonNode)JsonValue.Create(Origin + "/authz/" + id))]),
            ["finalize"] = Origin + "/finalize/" + order.Id,
        };
        if (order.Chain is not null)
        {
            json["certificate"] = Origin + "/cert/" + order.Id;
        }

        return json;
    }

    private JsonObject AuthorizationJson(AcmeFakeAuthorization authorization) => new()
    {
        ["status"] = authorization.Status,
        ["identifier"] = new JsonObject { ["type"] = "dns", ["value"] = authorization.Domain },
        ["challenges"] = new JsonArray(ChallengeJson(authorization)),
    };

    private JsonObject ChallengeJson(AcmeFakeAuthorization authorization)
    {
        var challenge = new JsonObject
        {
            ["type"] = "http-01",
            ["url"] = Origin + "/chall/" + authorization.Id,
            ["token"] = authorization.Token,
            ["status"] = authorization.Status,
        };
        if (authorization.Error is { } error)
        {
            challenge["error"] = new JsonObject { ["type"] = Unauthorized, ["detail"] = error };
        }

        return challenge;
    }

    private static bool Verify(JsonObject jws, JsonNode jwk)
    {
        using var key = AcmeFakeJws.ImportJwk(jwk);
        return AcmeFakeJws.Verify(jws, key);
    }
}
