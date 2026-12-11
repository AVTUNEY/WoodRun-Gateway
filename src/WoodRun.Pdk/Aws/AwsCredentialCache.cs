namespace WoodRun.Pdk.Aws;

internal sealed class AwsCredentialCache(IAwsCredentialSource source, TimeProvider time) : IAwsCredentialSource, IDisposable
{
    private static readonly TimeSpan _expiryWindow = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim _refresh = new(1, 1);
    private AwsCredentials? _current;

    public async ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        if (Fresh() is { } cached)
        {
            return AwsCredentialResult.Ok(cached);
        }

        await _refresh.WaitAsync(cancellationToken);
        try
        {
            if (Fresh() is { } refreshed)
            {
                return AwsCredentialResult.Ok(refreshed);
            }

            var result = await FetchSafelyAsync(cancellationToken);
            if (result.Credentials is { } credentials)
            {
                _current = credentials;
            }

            return result;
        }
        finally
        {
            _refresh.Release();
        }
    }

    public void Dispose() => _refresh.Dispose();

    private AwsCredentials? Fresh() =>
        _current is { } current && current.Expiration >= time.GetUtcNow() + _expiryWindow ? current : null;

    private async ValueTask<AwsCredentialResult> FetchSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await source.FetchAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidOperationException or FormatException or System.Text.Json.JsonException or System.Xml.XmlException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return AwsCredentialResult.Fail(exception.Message);
        }
    }
}
