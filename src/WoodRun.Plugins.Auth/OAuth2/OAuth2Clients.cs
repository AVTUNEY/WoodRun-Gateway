namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Clients
{
    public static ValueTask<OAuth2Client?> FindAsync(OAuth2Store store, string? clientId) =>
        string.IsNullOrEmpty(clientId) ? ValueTask.FromResult<OAuth2Client?>(null) : store.ClientByClientIdAsync(clientId);
}
