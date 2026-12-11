using System.Text.Json;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed record OAuth2Client(string Id, string? ConsumerId, string? ClientId, string? ClientSecret, bool HashSecret, IReadOnlyList<string>? RedirectUris, string? ClientType, JsonElement Json)
{
    public const string Public = "public";
    public const string Confidential = "confidential";

    public bool IsPublic => ClientType == Public;

    public bool IsConfidential => ClientType == Confidential;

    public Credential Credential { get; } = new(Id, ConsumerId, Json);

    public static OAuth2Client? From(JsonElement json) => OAuth2Json.Text(json, "id") is { } id
        ? new OAuth2Client(
            id,
            OAuth2Json.ForeignId(json, "consumer"),
            OAuth2Json.Text(json, OAuth2CredentialsSchema.ClientIdField),
            OAuth2Json.Text(json, OAuth2CredentialsSchema.ClientSecretField),
            OAuth2Json.Flag(json, OAuth2CredentialsSchema.HashSecretField),
            OAuth2Json.Strings(json, "redirect_uris"),
            OAuth2Json.Text(json, "client_type"),
            json)
        : null;
}
