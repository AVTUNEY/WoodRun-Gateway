using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Plugin(OAuth2Config config, OAuth2Store store, OAuth2Endpoints endpoints, OAuth2Authentication authentication) : IPluginHandler, IAccessPhase
{
    private const string TokenPath = "/oauth2/token";
    private const string AuthorizePath = "/oauth2/authorize";
    private const string Post = "POST";
    private const int MethodNotAllowed = 405;

    public ValueTask AccessAsync(PluginContext context)
    {
        var path = context.Request.Path;
        if (IsEndpoint(path, TokenPath))
        {
            return context.Request.Method == Post ? endpoints.Token.IssueAsync(context, store) : RejectMethod(context, "token");
        }

        if (IsEndpoint(path, AuthorizePath))
        {
            return context.Request.Method == Post ? endpoints.Authorize.AuthorizeAsync(context, store) : RejectMethod(context, "authorization");
        }

        return authentication.AuthenticateAsync(context, store);
    }

    private static bool IsEndpoint(string path, string endpoint) =>
        path.EndsWith(endpoint, StringComparison.Ordinal) || (path.Length > endpoint.Length && path[^1] == '/' && path.AsSpan(0, path.Length - 1).EndsWith(endpoint, StringComparison.Ordinal));

    private ValueTask RejectMethod(PluginContext context, string endpoint)
    {
        var description = "The HTTP method " + context.Request.Method + " is invalid for the " + endpoint + " endpoint";
        context.Response.ExitJson(MethodNotAllowed, OAuth2Errors.Create(OAuth2Errors.InvalidMethod, description), [new(OAuth2Challenge.Header, OAuth2Challenge.For(config.Realm, OAuth2Errors.InvalidMethod, description))]);
        return ValueTask.CompletedTask;
    }
}
