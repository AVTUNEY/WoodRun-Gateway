using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Scopes
{
    private const string ScopeParameter = "scope";

    public static (string? Scope, JsonObject? Error) Retrieve(OAuth2Parameters parameters, OAuth2Config config)
    {
        if (config.Scopes is { } allowed && parameters.IsPresent(ScopeParameter))
        {
            if (parameters.Text(ScopeParameter) is not { } scope)
            {
                return (null, OAuth2Errors.Create(OAuth2Errors.InvalidScope, "scope must be a string"));
            }

            var scopes = new List<string>();
            foreach (var word in OAuth2LuaText.Words(scope))
            {
                if (!OAuth2LuaText.Contains(allowed, word))
                {
                    return (null, OAuth2Errors.Create(OAuth2Errors.InvalidScope, "\"" + word + "\" is an invalid scope"));
                }

                scopes.Add(word);
            }

            return (scopes.Count > 0 ? string.Join(' ', scopes) : null, null);
        }

        if (!parameters.IsTruthy(ScopeParameter) && config.MandatoryScope)
        {
            return (null, OAuth2Errors.Create(OAuth2Errors.InvalidScope, "You must specify a scope"));
        }

        return (null, null);
    }

    public static bool AreAllowed(string? tokenScope, IReadOnlyList<string>? allowed)
    {
        if (tokenScope is null)
        {
            return true;
        }

        foreach (var scope in OAuth2LuaText.Words(tokenScope))
        {
            if (!OAuth2LuaText.Contains(allowed, scope))
            {
                return false;
            }
        }

        return true;
    }
}
