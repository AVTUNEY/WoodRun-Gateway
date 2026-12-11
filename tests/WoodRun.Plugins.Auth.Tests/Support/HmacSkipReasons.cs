namespace WoodRun.Plugins.Auth.Tests.Support;

internal static class HmacSkipReasons
{
    public const string NeedsDatabase = "Admin API writes need the Postgres entity store (Docker); without a database the Admin API answers 405";
}
