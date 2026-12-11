using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Jwt;

internal sealed class JwtAuthenticator(JwtConfig config, JwtSecrets secrets, TimeProvider time)
{
    private readonly string _base = config.Realm is { } realm ? $"Bearer realm=\"{realm}\"" : "Bearer";
    private readonly string _withError = config.Realm is { } errorRealm ? $"Bearer realm=\"{errorRealm}\", error=\"invalid_token\"" : "Bearer error=\"invalid_token\"";
    private readonly string _claimName = config.KeyClaimName ?? "iss";

    public (JwtSecret? Secret, string? Token, JwtFailure? Failure) Authenticate(PluginContext context)
    {
        var tokens = JwtTokens.Find(context, config);
        if (tokens.Count != 1 || tokens[0] is not { } text)
        {
            return Fail(tokens.Count switch
            {
                0 => JwtFailure.Message("Unauthorized", _base),
                1 => Error("Unrecognizable token"),
                _ => Error("Multiple tokens provided"),
            });
        }

        var (token, decodeError) = JwtToken.Decode(text);
        if (token is null)
        {
            return Fail(Error("Bad token; " + decodeError));
        }

        if (KeyOf(token) is not { } key)
        {
            return Fail(Error($"No mandatory '{_claimName}' in claims"));
        }

        if (key.Length == 0)
        {
            return Fail(Error($"Invalid '{_claimName}' in claims"));
        }

        return secrets.Find(key) is { } secret ? Verify(token, secret, text) : Fail(Error($"No credentials found for given '{_claimName}'"));
    }

    private (JwtSecret?, string?, JwtFailure?) Verify(JwtToken token, JwtSecret secret, string text)
    {
        if (token.Algorithm != secret.Algorithm)
        {
            return Fail(Error("Invalid algorithm"));
        }

        if (KeyBytes(secret) is not { } key)
        {
            return Fail(Error("Invalid key/secret"));
        }

        if (!JwtSignatures.Verify(token, secret, key))
        {
            return Fail(Error("Invalid signature"));
        }

        var now = time.GetUtcNow().ToUnixTimeSeconds();
        var errors = JwtClaims.Verify(token, config.ClaimsToVerify, now) ?? JwtClaims.CheckMaximumExpiration(token, config.MaximumExpiration ?? 0, now);
        return errors is null ? (secret, text, null) : Fail(new JwtFailure(errors, _withError));
    }

    private byte[]? KeyBytes(JwtSecret secret) => secret.IsSymmetric
        ? config.SecretIsBase64 ? Base64Url.Decode(secret.Secret) : secret.Secret is { } plain ? Encoding.UTF8.GetBytes(plain) : null
        : secret.PublicKey is null ? null : [];

    private string? KeyOf(JwtToken token) => (token.Claim(_claimName) ?? token.Header[_claimName]) switch
    {
        null => null,
        JsonValue value when value.GetValueKind() == JsonValueKind.False => null,
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        _ => throw new InvalidOperationException($"'{_claimName}' must be a string to look up a credential"),
    };

    private JwtFailure Error(string message) => JwtFailure.Message(message, _withError);

    private static (JwtSecret?, string?, JwtFailure?) Fail(JwtFailure failure) => (null, null, failure);
}
