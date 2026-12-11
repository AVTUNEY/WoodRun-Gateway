using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Client;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Azure;

internal sealed class AzureTokenClient(LlmHttp http, AzureIdentityOptions options, TimeProvider time)
{
    private const string FormContentType = "application/x-www-form-urlencoded";
    private const string JsonContentType = "application/json";
    private const string MetadataApiVersion = "2018-02-01";
    private const string ScopeSuffix = "/.default";
    private const string TokenPath = "/oauth2/v2.0/token";
    private const string InvalidTokenResponse = "invalid token response";
    private const int LastSuccessStatus = 299;

    public async ValueTask<LlmResult<AzureAccessToken>> RequestAsync(AzureCredentials credentials, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        var response = credentials.UsesClientSecret
            ? await http.SendAsync(TokenUrl(credentials), ClientSecretForm(credentials), LlmUpstreamUrls.PostMethod, [new("Accept", JsonContentType), new("Content-Type", FormContentType)], LlmHttpOptions.Default, cancellationToken)
            : await http.SendAsync(MetadataUrl(credentials), "", HttpMethod.Get.Method, [new("Accept", JsonContentType), new("Metadata", "true")], LlmHttpOptions.Default, cancellationToken);
        if (response.Error is { } error)
        {
            return LlmResults.Fail<AzureAccessToken>(error);
        }

        if (response.Status > LastSuccessStatus)
        {
            return LlmResults.Fail<AzureAccessToken>(string.Concat("token endpoint returned status ", response.Status.ToString(CultureInfo.InvariantCulture), ": ", response.Body));
        }

        return Parse(response.Body);
    }

    private LlmResult<AzureAccessToken> Parse(string? body)
    {
        JsonObject? parsed;
        try
        {
            parsed = body is null ? null : JsonNode.Parse(body) as JsonObject;
        }
        catch (JsonException)
        {
            parsed = null;
        }

        if (LuaJson.AsString(parsed?["access_token"]) is not { } token || Seconds(parsed!["expires_in"]) is not { } lifetime)
        {
            return LlmResults.Fail<AzureAccessToken>(InvalidTokenResponse);
        }

        return LlmResults.Ok(new AzureAccessToken(token, time.GetUtcNow().AddSeconds(lifetime)));
    }

    private static double? Seconds(JsonNode? node) =>
        LuaJson.AsNumber(node) ?? (double.TryParse(LuaJson.AsString(node), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : null);

    private string TokenUrl(AzureCredentials credentials) =>
        string.Concat(options.AuthorityHost.TrimEnd('/'), "/", Uri.EscapeDataString(credentials.TenantId!), TokenPath);

    private string ClientSecretForm(AzureCredentials credentials) => string.Concat(
        "grant_type=client_credentials&client_id=", Uri.EscapeDataString(credentials.ClientId!),
        "&client_secret=", Uri.EscapeDataString(credentials.ClientSecret!),
        "&scope=", Uri.EscapeDataString(options.Resource + ScopeSuffix));

    private string MetadataUrl(AzureCredentials credentials)
    {
        var url = string.Concat(options.InstanceMetadataUrl, "?api-version=", MetadataApiVersion, "&resource=", Uri.EscapeDataString(options.Resource));
        return credentials.ClientId is { } clientId ? string.Concat(url, "&client_id=", Uri.EscapeDataString(clientId)) : url;
    }
}
