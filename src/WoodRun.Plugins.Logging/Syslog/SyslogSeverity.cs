namespace WoodRun.Plugins.Logging.Syslog;

internal static class SyslogSeverity
{
    public const string Default = "info";

    public static readonly string[] Names = ["debug", "info", "notice", "warning", "err", "crit", "alert", "emerg"];

    public static int Level(string name) => name switch
    {
        "debug" => 7,
        "info" => 6,
        "notice" => 5,
        "warning" => 4,
        "err" => 3,
        "crit" => 2,
        "alert" => 1,
        _ => 0,
    };

    public static string ForStatus(int status, string successful, string clientErrors, string serverErrors) =>
        status >= 500 ? serverErrors : status >= 400 ? clientErrors : successful;
}
