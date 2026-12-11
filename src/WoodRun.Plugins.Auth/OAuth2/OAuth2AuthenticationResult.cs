namespace WoodRun.Plugins.Auth.OAuth2;

internal enum OAuth2AuthenticationResult
{
    Authenticated,
    MissingToken,
    InvalidToken,
    Exited,
}
