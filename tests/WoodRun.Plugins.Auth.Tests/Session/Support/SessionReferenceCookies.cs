namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal static class SessionReferenceCookies
{
    public const string Secret = "ultra top secret session";
    public const long IssuedAt = 1796889600;
    public const string ConsumerId = "11111111-1111-4111-8111-111111111111";
    public const string CredentialId = "22222222-2222-4222-8222-222222222222";
    public const string Subject = "coop";

    public static IReadOnlyList<string> Load(string name) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Session", "Fixtures", $"reference-{name}.txt"));

    public static string Pair(string setCookie) => setCookie[..setCookie.IndexOf(';', StringComparison.Ordinal)];

    public static string Value(string setCookie) => Pair(setCookie)[(setCookie.IndexOf('=', StringComparison.Ordinal) + 1)..];

    public static string CookieHeader(IEnumerable<string> setCookies) => string.Join("; ", setCookies.Select(Pair));
}
