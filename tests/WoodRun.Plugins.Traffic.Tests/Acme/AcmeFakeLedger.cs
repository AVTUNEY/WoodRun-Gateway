using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeLedger
{
    private readonly ConcurrentDictionary<string, bool> _nonces = new(StringComparer.Ordinal);
    private int _next;

    public ConcurrentDictionary<string, JsonNode> Accounts { get; } = new(StringComparer.Ordinal);

    public ConcurrentDictionary<int, AcmeFakeOrder> Orders { get; } = new();

    public ConcurrentDictionary<int, AcmeFakeAuthorization> Authorizations { get; } = new();

    public ConcurrentQueue<JsonObject> AccountPayloads { get; } = new();

    public ConcurrentQueue<string> Validations { get; } = new();

    public int NextId() => Interlocked.Increment(ref _next);

    public string IssueNonce()
    {
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        _nonces[nonce] = true;
        return nonce;
    }

    public bool UseNonce(string? nonce) => nonce is not null && _nonces.TryRemove(nonce, out _);

    public string? AccountFor(JsonNode jwk)
    {
        var thumbprint = AcmeFakeJws.Thumbprint(jwk);
        return Accounts.FirstOrDefault(pair => AcmeFakeJws.Thumbprint(pair.Value) == thumbprint).Key;
    }
}
