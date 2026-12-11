using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Pkce
{
    public const string S256 = "S256";

    private const string ChallengeParameter = "code_challenge";
    private const string MethodParameter = "code_challenge_method";
    private const string VerifierParameter = "code_verifier";
    private const string LowerS256 = "s256";
    private const string None = "none";
    private const string Strict = "strict";
    private const int MinimumVerifierLength = 43;
    private const int MaximumVerifierLength = 128;

    public static (string? Challenge, string? Error, string Method) RetrieveChallenge(OAuth2Parameters parameters)
    {
        var hasMethod = parameters.IsTruthy(MethodParameter);
        var hasChallenge = parameters.IsTruthy(ChallengeParameter);
        if (hasMethod && !hasChallenge)
        {
            return (null, "code_challenge is required when code_method is present", S256);
        }

        if (!hasChallenge)
        {
            return (null, null, S256);
        }

        var challenge = parameters.Coerced(ChallengeParameter) ?? throw new InvalidOperationException("bad argument #1 to 'gsub' (string expected)");
        if (OAuth2Base64.DecodeUrl(challenge) is { } decoded)
        {
            challenge = OAuth2Base64.EncodeUrl(decoded);
        }

        if (hasMethod && parameters.Text(MethodParameter) != S256)
        {
            if (parameters.Text(MethodParameter) != LowerS256)
            {
                return (challenge, "code_challenge_method is not supported, must be S256", S256);
            }
        }

        return (challenge, null, S256);
    }

    public static bool IsRequired(OAuth2Config config, OAuth2Client? client, bool usedPkce = false) =>
        client is not null
        && (usedPkce || (client.IsPublic && config.Pkce != None) || (client.IsConfidential && config.Pkce == Strict));

    public static JsonObject? ValidateVerifier(OAuth2Parameters parameters, OAuth2AuthorizationCode code)
    {
        if (!parameters.IsTruthy(VerifierParameter))
        {
            return OAuth2Errors.Create(OAuth2Errors.InvalidRequest, "code_verifier is required for PKCE authorization requests");
        }

        if (parameters.Text(VerifierParameter) is not { } verifier)
        {
            return OAuth2Errors.Create(OAuth2Errors.InvalidRequest, "code_verifier is not a string");
        }

        var length = Encoding.UTF8.GetByteCount(verifier);
        if (length is < MinimumVerifierLength or > MaximumVerifierLength)
        {
            return OAuth2Errors.Create(OAuth2Errors.InvalidRequest, "code_verifier must be between 43 and 128 characters");
        }

        var challenge = OAuth2Base64.EncodeUrl(SHA256.HashData(Encoding.UTF8.GetBytes(verifier)));
        return code.Challenge is null || challenge != code.Challenge
            ? OAuth2Errors.Create(OAuth2Errors.InvalidGrant, OAuth2Errors.InvalidCode)
            : null;
    }
}
