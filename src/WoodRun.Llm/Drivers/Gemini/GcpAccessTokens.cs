using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Client;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GcpAccessTokens
{
    private const string GrantPrefix = "grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer&assertion=";
    private const string FormContentType = "application/x-www-form-urlencoded";
    private const int Ok = 200;
    private const double DefaultExpiresInSeconds = 3600;

    public static async ValueTask<LlmResult<GcpAccessToken>> MintAsync(GcpServiceAccount account, LlmHttp http, TimeProvider time, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var body = GrantPrefix + GcpJwtAssertion.Create(account, now);
        var headers = new List<KeyValuePair<string, string>> { new("Content-Type", FormContentType), new("Accept", "application/json") };
        var response = await http.SendAsync(account.TokenUri, body, "POST", headers, LlmHttpOptions.Default, cancellationToken);
        if (response.Error is { } error)
        {
            return LlmResults.Fail<GcpAccessToken>("GCP access token request failed: " + error);
        }

        if (response.Status != Ok || Parse(response.Body) is not { } token)
        {
            return LlmResults.Fail<GcpAccessToken>("GCP access token request failed: status code " + response.Status.ToString(CultureInfo.InvariantCulture));
        }

        return LlmResults.Ok(new GcpAccessToken(token.Value, now.AddSeconds(token.ExpiresIn)));
    }

    private static (string Value, double ExpiresIn)? Parse(string? body)
    {
        try
        {
            var parsed = JsonNode.Parse(body ?? "");
            return LuaJson.AsString(LuaTables.Get(parsed, "access_token")) is { } value
                ? (value, LuaJson.AsNumber(LuaTables.Get(parsed, "expires_in")) ?? DefaultExpiresInSeconds)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
