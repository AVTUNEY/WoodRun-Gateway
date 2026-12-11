namespace WoodRun.Plugins.Logging.Syslog;

internal static class SyslogFacility
{
    private const int FacilityShift = 8;
    private const int FirstLocal = 16;

    public static int Code(string facility) => facility switch
    {
        "kern" => 0,
        "user" => 1,
        "mail" => 2,
        "daemon" => 3,
        "auth" => 4,
        "syslog" => 5,
        "lpr" => 6,
        "news" => 7,
        "uucp" => 8,
        "cron" => 9,
        "authpriv" => 10,
        "ftp" => 11,
        _ when facility.StartsWith("local", StringComparison.Ordinal) => FirstLocal + (facility[^1] - '0'),
        _ => 1,
    };

    public static int Priority(string facility, string severity) => (Code(facility) * FacilityShift) + SyslogSeverity.Level(severity);
}
