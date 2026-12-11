using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Gemini;

public sealed record GcpServiceAccount(string ClientEmail, string PrivateKey, string TokenUri)
{
    public const string DefaultTokenUri = "https://oauth2.googleapis.com/token";

    public static LlmResult<GcpServiceAccount> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(json);
        }
        catch (JsonException exception)
        {
            return LlmResults.Fail<GcpServiceAccount>(exception.Message);
        }

        var email = LuaJson.AsString(LuaTables.Get(parsed, "client_email"));
        var key = LuaJson.AsString(LuaTables.Get(parsed, "private_key"));
        if (email is null || key is null)
        {
            return LlmResults.Fail<GcpServiceAccount>("service account JSON needs client_email and private_key");
        }

        if (!IsRsaKey(key))
        {
            return LlmResults.Fail<GcpServiceAccount>("service account private_key is not an RSA private key");
        }

        return LlmResults.Ok(new GcpServiceAccount(email, key, LuaJson.AsString(LuaTables.Get(parsed, "token_uri")) ?? DefaultTokenUri));
    }

    private static bool IsRsaKey(string pem)
    {
        using var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            return false;
        }
    }
}
