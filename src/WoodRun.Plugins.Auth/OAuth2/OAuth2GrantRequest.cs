namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed record OAuth2GrantRequest(string? GrantType, OAuth2Parameters Parameters, OAuth2Client? Client);
