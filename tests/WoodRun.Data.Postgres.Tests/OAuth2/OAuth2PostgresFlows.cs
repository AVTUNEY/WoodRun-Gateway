using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

internal sealed partial class OAuth2PostgresFlows(OAuth2PostgresGateway gateway)
{
    public async Task<string> ProvisionCodeAsync(string host = "oauth2.test", string clientId = "clientid123", string? challenge = null)
    {
        var body = new JsonObject
        {
            ["provision_key"] = "provision123",
            ["client_id"] = clientId,
            ["scope"] = "email",
            ["response_type"] = "code",
            ["state"] = "hello",
            ["authenticated_userid"] = "userid123",
        };
        if (challenge is not null)
        {
            body["code_challenge"] = challenge;
            body["code_method"] = "S256";
        }

        var json = await SuccessAsync(await PostAsync("/oauth2/authorize", host, body));
        return CodeInRedirect().Match(json["redirect_uri"]!.GetValue<string>()).Groups[1].Value;
    }

    public async Task<JsonObject> ProvisionTokenAsync(string host = "oauth2.test", string clientId = "clientid123", string? secret = "secret123", string? challenge = null, string? verifier = null)
    {
        var code = await ProvisionCodeAsync(host, clientId, challenge);
        var body = new JsonObject { ["code"] = code, ["client_id"] = clientId, ["grant_type"] = "authorization_code" };
        if (secret is not null)
        {
            body["client_secret"] = secret;
        }

        if (verifier is not null)
        {
            body["code_verifier"] = verifier;
        }

        return await SuccessAsync(await PostAsync("/oauth2/token", host, body));
    }

    public async Task<JsonObject> RefreshAsync(string refreshToken, string host = "oauth2.test") =>
        await SuccessAsync(await PostAsync("/oauth2/token", host, new() { ["refresh_token"] = refreshToken, ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["grant_type"] = "refresh_token" }));

    public Task<HttpResponseMessage> PostAsync(string path, string host, JsonObject body, IEnumerable<(string, string)>? headers = null, bool ssl = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body), Headers = { Host = host } };
        foreach (var (name, value) in headers ?? [])
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        return (ssl ? gateway.ProxySsl : gateway.Proxy).SendAsync(request, TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> GetAsync(string path, string host, params (string, string)[] headers)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path) { Headers = { Host = host } };
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        return gateway.ProxySsl.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static (string Challenge, string Verifier) PkceTokens(string? verifier = null)
    {
        verifier ??= string.Concat(Enumerable.Range(0, 50).Select(static _ => (char)RandomNumberGenerator.GetInt32('A', 'Z' + 1)));
        var challenge = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return (challenge, verifier);
    }

    public static async Task<JsonObject> JsonAsync(HttpResponseMessage response, int status)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(status == (int)response.StatusCode, text);
        return JsonNode.Parse(text)!.AsObject();
    }

    private static Task<JsonObject> SuccessAsync(HttpResponseMessage response) => JsonAsync(response, 200);

    [GeneratedRegex(@"^http://google\.test/callback\?code=(\w{32})&state=hello$", RegexOptions.CultureInvariant)]
    private static partial Regex CodeInRedirect();
}
