namespace WoodRun.Llm.Drivers.Azure;

internal sealed class AzureManagedIdentity(AzureCredentials credentials, AzureTokenClient client, AzureIdentityOptions options, TimeProvider time) : ILlmIdentity
{
    private AzureAccessToken? _token;

    public AzureCredentials Credentials { get; } = credentials;

    public ValueTask<LlmResult<AzureAccessToken>> GetTokenAsync(CancellationToken cancellationToken)
    {
        var current = Volatile.Read(ref _token);
        if (current is not null && time.GetUtcNow() < current.ExpiresAt - options.RefreshMargin)
        {
            return ValueTask.FromResult(LlmResults.Ok(current));
        }

        return RefreshAsync(cancellationToken);
    }

    private async ValueTask<LlmResult<AzureAccessToken>> RefreshAsync(CancellationToken cancellationToken)
    {
        var fetched = await client.RequestAsync(Credentials, cancellationToken);
        if (fetched.Value is { } token)
        {
            Interlocked.Exchange(ref _token, token);
        }

        return fetched;
    }
}
