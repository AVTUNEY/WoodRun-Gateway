using System.Text;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Challenge
{
    public const string Header = "WWW-Authenticate";

    private const string Bearer = "Bearer";

    public static string For(string? realm, string? error = null, string? description = null)
    {
        var parameters = new StringBuilder();
        Append(parameters, "realm", string.IsNullOrEmpty(realm) ? null : realm);
        Append(parameters, "error", error);
        Append(parameters, "error_description", description);
        return parameters.Length == 0 ? Bearer : Bearer + " " + parameters;
    }

    private static void Append(StringBuilder parameters, string name, string? value)
    {
        if (value is null)
        {
            return;
        }

        if (parameters.Length > 0)
        {
            parameters.Append(", ");
        }

        parameters.Append(name).Append("=\"").Append(value).Append('"');
    }
}
