using System.Collections.Frozen;
using System.Text.Json;
using WoodRun.Core.Snapshots;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Index
{
    public const string SharedKey = "oauth2";

    private OAuth2Index(
        FrozenDictionary<string, OAuth2Client> clientsByClientId,
        FrozenDictionary<string, OAuth2Client> clientsById,
        FrozenDictionary<string, OAuth2Token> tokensByAccessToken,
        FrozenDictionary<string, OAuth2Token> tokensByRefreshToken,
        FrozenDictionary<string, OAuth2AuthorizationCode> codes)
    {
        ClientsByClientId = clientsByClientId;
        ClientsById = clientsById;
        TokensByAccessToken = tokensByAccessToken;
        TokensByRefreshToken = tokensByRefreshToken;
        Codes = codes;
    }

    public FrozenDictionary<string, OAuth2Client> ClientsByClientId { get; }

    public FrozenDictionary<string, OAuth2Client> ClientsById { get; }

    public FrozenDictionary<string, OAuth2Token> TokensByAccessToken { get; }

    public FrozenDictionary<string, OAuth2Token> TokensByRefreshToken { get; }

    public FrozenDictionary<string, OAuth2AuthorizationCode> Codes { get; }

    public static OAuth2Index Build(ConfigSnapshot snapshot)
    {
        var clients = Rows(snapshot, OAuth2CredentialsSchema.Name).Select(OAuth2Client.From).OfType<OAuth2Client>().ToList();
        var tokens = Rows(snapshot, OAuth2TokensSchema.Name).Select(OAuth2Token.From).OfType<OAuth2Token>().ToList();
        var codes = Rows(snapshot, OAuth2AuthorizationCodesSchema.Name).Select(OAuth2AuthorizationCode.From).OfType<OAuth2AuthorizationCode>().ToList();
        return new OAuth2Index(
            By(clients, static client => client.ClientId),
            By(clients, static client => client.Id),
            By(tokens, static token => token.AccessToken),
            By(tokens, static token => token.RefreshToken),
            By(codes, static code => code.Code));
    }

    private static IEnumerable<JsonElement> Rows(ConfigSnapshot snapshot, string entity) =>
        snapshot.FindTable(entity) is EntityTable<UntypedEntity> table ? table.JsonRows : [];

    private static FrozenDictionary<string, T> By<T>(IEnumerable<T> items, Func<T, string?> key)
    {
        var byKey = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (key(item) is { } text)
            {
                byKey.TryAdd(text, item);
            }
        }

        return byKey.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
