using System.Buffers;
using System.Text;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapAuthVerifier(LdapAuthConfig config, LdapAuthCache cache, LdapAuthenticator authenticator, ILogger logger)
{
    private const string NegativeTtl = "opts.ttl must be >= 0";
    private const string Unreachable = "LDAP server could not be reached";

    private readonly LdapHeaderType _headerType = new(config.HeaderType, logger);
    private readonly LdapAuthCacheKey _cacheKey = new(config);

    public ValueTask<LdapCredential?> VerifyAsync(string header)
    {
        var lookup = Lookup(header);
        if (!lookup.HasCredentials)
        {
            return default;
        }

        if (config.CacheTtl < 0)
        {
            throw new InvalidOperationException(NegativeTtl);
        }

        return lookup.Entry is { } entry ? new ValueTask<LdapCredential?>(Accept(entry)) : LoadAsync(lookup);
    }

    private LdapCacheLookup Lookup(string header)
    {
        if (!_headerType.TryFindEncoded(header, out var encoded))
        {
            return default;
        }

        var buffer = ArrayPool<byte>.Shared.Rent(LdapAuthBase64.MaximumDecodedLength(encoded.Length));
        try
        {
            if (!LdapAuthBase64.TryDecode(encoded, buffer, out var written)
                || !LdapAuthCredentials.TrySplit(buffer.AsSpan(0, written), out var username, out var password))
            {
                LdapAuthLog.CredentialsNotFound(logger);
                return default;
            }

            Span<char> key = stackalloc char[LdapAuthCacheKey.Length];
            _cacheKey.Write(username, password, key);
            return cache.Find(key) is { } entry ? LdapCacheLookup.Hit(entry) : LdapCacheLookup.Miss(new string(key), username.ToArray(), password.ToArray());
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async ValueTask<LdapCredential?> LoadAsync(LdapCacheLookup lookup)
    {
        var entry = await cache.LoadAsync(lookup.Key!, config.CacheTtl, (Verifier: this, Lookup: lookup), static state => state.Verifier.BindAsync(state.Lookup));
        return Accept(entry);
    }

    private async Task<LdapAuthCacheEntry> BindAsync(LdapCacheLookup lookup)
    {
        var outcome = await authenticator.AuthenticateAsync(lookup.Username!, lookup.Password!);
        var credential = outcome == LdapBindOutcome.Authenticated
            ? LdapCredential.Create(lookup.Key!, Encoding.UTF8.GetString(lookup.Username!), Encoding.UTF8.GetString(lookup.Password!))
            : null;
        return new LdapAuthCacheEntry(outcome, credential, 0);
    }

    private static LdapCredential? Accept(LdapAuthCacheEntry entry) => entry.Outcome switch
    {
        LdapBindOutcome.Authenticated => entry.Credential,
        LdapBindOutcome.Rejected => null,
        _ => throw new IOException(Unreachable),
    };
}
