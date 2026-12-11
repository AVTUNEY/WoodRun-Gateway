namespace WoodRun.Plugins.Auth.Session;

internal static class SessionErrors
{
    public const string MissingCookie = "missing session cookie";
    public const string UnableToLoad = "unable to load session";
    public const string UnableToStore = "unable to store session data";
    public const string UnableToDestroy = "unable to destroy session";

    public static string With(string? cause, string message) => cause is null ? message : string.Concat(message, " (", cause, ")");
}
