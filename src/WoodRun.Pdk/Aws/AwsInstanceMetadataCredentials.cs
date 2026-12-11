using System.Text;

namespace WoodRun.Pdk.Aws;

internal sealed class AwsInstanceMetadataCredentials(HttpMessageInvoker invoker) : IAwsCredentialSource
{
    private const string Host = "http://169.254.169.254";
    private const string TokenPath = "/latest/api/token";
    private const string RolesPath = "/latest/meta-data/iam/security-credentials/";
    private const string TokenHeader = "X-aws-ec2-metadata-token";
    private const string TokenTtlHeader = "X-aws-ec2-metadata-token-ttl-seconds";
    private const string TokenTtlSeconds = "300";
    private const int Ok = 200;
    private const int NotFound = 404;

    private static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(5000);

    public async ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        var token = await TokenAsync(cancellationToken);
        var (roleStatus, roleName) = await GetAsync(RolesPath, token, cancellationToken);
        if (roleStatus != Ok)
        {
            return AwsCredentialResult.Fail($"Fetching role name from EC2 metadata service returned status code {roleStatus} with body: {roleName}");
        }

        var (status, body) = await GetAsync(RolesPath + roleName, token, cancellationToken);
        if (status == NotFound)
        {
            return AwsCredentialResult.Fail($"Unable to request EC2 IAM credentials for role {roleName} Request returned status code 404.");
        }

        if (status != Ok)
        {
            return AwsCredentialResult.Fail($"Unable to request EC2 IAM credentials for role{roleName} Request returned status code {status} {body}");
        }

        return AwsMetadataCredentialsJson.Read(Encoding.UTF8.GetBytes(body)) is { } credentials
            ? AwsCredentialResult.Ok(credentials)
            : AwsCredentialResult.Fail($"Unable to request EC2 IAM credentials for role {roleName} Request returned unexpected result {body}");
    }

    private async ValueTask<string?> TokenAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, Host + TokenPath);
            request.Headers.TryAddWithoutValidation(TokenTtlHeader, TokenTtlSeconds);
            var (status, body) = await SendAsync(request, cancellationToken);
            return status == Ok ? body : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async ValueTask<(int Status, string Body)> GetAsync(string path, string? token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Host + path);
        if (token is not null)
        {
            request.Headers.TryAddWithoutValidation(TokenHeader, token);
        }

        return await SendAsync(request, cancellationToken);
    }

    private async ValueTask<(int Status, string Body)> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);
        using var response = await invoker.SendAsync(request, timeout.Token);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token));
    }
}
