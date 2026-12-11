using System.Text;

namespace WoodRun.Pdk.Aws;

internal sealed class AwsContainerCredentials(AwsEnvironment environment, HttpMessageInvoker invoker) : IAwsCredentialSource
{
    private const string RelativeUriHost = "http://169.254.170.2";
    private const int Ok = 200;

    private static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(5000);
    private static readonly string[] _allowedHttpHosts = ["localhost", "127.0.0.1", "169.254.170.23"];

    public async ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        if (FullUri() is not { } uri)
        {
            return AwsCredentialResult.Fail("No URI environment variables found for RemoteCredentials");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (AuthorizationToken() is { } token)
        {
            request.Headers.TryAddWithoutValidation("Authorization", token);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);
        using var response = await invoker.SendAsync(request, timeout.Token);
        var body = await response.Content.ReadAsByteArrayAsync(timeout.Token);
        if ((int)response.StatusCode != Ok)
        {
            return AwsCredentialResult.Fail($"Unable to request RemoteCredentials request returned status code {(int)response.StatusCode} {Encoding.UTF8.GetString(body)}");
        }

        return AwsMetadataCredentialsJson.Read(body) is { } credentials
            ? AwsCredentialResult.Ok(credentials)
            : AwsCredentialResult.Fail("Unable to request RemoteCredentials: unexpected result");
    }

    private Uri? FullUri()
    {
        if (environment.Get("AWS_CONTAINER_CREDENTIALS_RELATIVE_URI") is { } relative)
        {
            return new Uri(RelativeUriHost + relative);
        }

        if (environment.Get("AWS_CONTAINER_CREDENTIALS_FULL_URI") is not { } full || !Uri.TryCreate(full, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var allowed = uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && _allowedHttpHosts.Contains(uri.Host, StringComparer.Ordinal));
        return allowed ? uri : null;
    }

    private string? AuthorizationToken() =>
        environment.Get("AWS_CONTAINER_AUTHORIZATION_TOKEN_FILE") is { } file
            ? environment.ReadFile(file) ?? throw new IOException("Failed reading AWS_CONTAINER_AUTHORIZATION_TOKEN_FILE: " + file)
            : environment.Get("AWS_CONTAINER_AUTHORIZATION_TOKEN");
}
