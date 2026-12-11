using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Errors
{
    public const string ErrorField = "error";
    public const string DescriptionField = "error_description";
    public const string InvalidRequest = "invalid_request";
    public const string InvalidClient = "invalid_client";
    public const string InvalidScope = "invalid_scope";
    public const string InvalidGrant = "invalid_grant";
    public const string InvalidToken = "invalid_token";
    public const string InvalidProvisionKey = "invalid_provision_key";
    public const string InvalidAuthenticatedUserId = "invalid_authenticated_userid";
    public const string AccessDenied = "access_denied";
    public const string UnsupportedResponseType = "unsupported_response_type";
    public const string UnsupportedGrantType = "unsupported_grant_type";
    public const string InvalidMethod = "invalid_method";
    public const string MustUseHttps = "You must use HTTPS";
    public const string InvalidProvisionKeyDescription = "Invalid provision_key";
    public const string MissingAuthenticatedUserId = "Missing authenticated_userid parameter";
    public const string InvalidClientAuthentication = "Invalid client authentication";
    public const string RedirectUriMismatch = "Invalid redirect_uri that does not match with any redirect_uri created with the application";
    public const string InvalidCode = "Invalid code";
    public const string InvalidRefreshToken = "Invalid refresh_token";
    public const string TokenMissing = "The access token is missing";
    public const string TokenInvalid = "The access token is invalid or has expired";
    public const string GlobalTokenOnLocalPlugin = "The access token is global, but the current plugin is configured without 'global_credentials'";

    public static JsonObject Create(string error, string description) =>
        new() { [ErrorField] = error, [DescriptionField] = description };

    public static bool IsError(JsonObject response) => response.ContainsKey(ErrorField);
}
