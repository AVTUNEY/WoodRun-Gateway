using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeVaultLogin
{
    private const string TokenMethod = "token";
    private const string KubernetesMethod = "kubernetes";
    private const string DefaultAuthPath = "kubernetes";
    private const string DefaultJwtPath = "/var/run/secrets/kubernetes.io/serviceaccount/token";

    public static async Task<(string? Token, string? Error)> TokenAsync(AcmeVaultStorageConfig config, AcmeVaultApi api, CancellationToken cancellationToken)
    {
        var method = config.AuthMethod.ToLowerInvariant();
        if (method == TokenMethod)
        {
            return (config.Token, null);
        }

        if (method != KubernetesMethod)
        {
            return (null, "Unknown authentication method");
        }

        string jwt;
        try
        {
            jwt = await File.ReadAllTextAsync(config.JwtPath ?? DefaultJwtPath, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, exception.Message);
        }

        var payload = new JsonObject { ["role"] = config.AuthRole, ["jwt"] = jwt };
        var (response, error) = await api.CallAsync(HttpMethod.Post, "/v1/auth/" + (config.AuthPath ?? DefaultAuthPath) + "/login", payload, cancellationToken);
        if (error is not null)
        {
            return (null, error);
        }

        return AcmeJson.Text(AcmeJson.Field(response, "auth"), "client_token") is { } token ? (token, null) : (null, "Could not authenticate");
    }
}
