namespace WoodRun.Plugins.Auth.Session;

internal readonly record struct SessionOpenResult(bool Ok, string? Error, bool AudienceError)
{
    public static SessionOpenResult Opened => new(true, null, false);

    public static SessionOpenResult Fail(string error) => new(false, error, false);

    public static SessionOpenResult MissingAudience => new(false, "missing session audience", true);
}
