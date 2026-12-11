namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeHttpChallenge(IAcmeStorage storage)
{
    public const string Type = "http-01";

    private const string UriMarker = ".well-known/acme-challenge/";
    private const double ChallengeTtl = 3600;

    public Task<string?> RegisterAsync(string token, string response, CancellationToken cancellationToken) =>
        storage.SetAsync(Key(token), response, ChallengeTtl, cancellationToken);

    public Task<string?> CleanupAsync(string token, CancellationToken cancellationToken) =>
        storage.DeleteAsync(Key(token), cancellationToken);

    public async Task<AcmeChallengeAnswer> ServeAsync(string requestUri, CancellationToken cancellationToken)
    {
        var marker = requestUri.IndexOf(UriMarker, StringComparison.Ordinal);
        var token = marker < 0 ? "" : requestUri[(marker + UriMarker.Length)..];
        var newline = token.IndexOf('\n', StringComparison.Ordinal);
        token = newline < 0 ? token : token[..newline];
        if (token.Length == 0)
        {
            return new AcmeChallengeAnswer(400, null);
        }

        var read = await storage.GetAsync(Key(token), cancellationToken);
        if (read.Error is not null)
        {
            return new AcmeChallengeAnswer(500, null);
        }

        return read.Value is { } value ? new AcmeChallengeAnswer(200, value + "\n") : new AcmeChallengeAnswer(404, null);
    }

    private static string Key(string token) => token + "#" + Type;
}
