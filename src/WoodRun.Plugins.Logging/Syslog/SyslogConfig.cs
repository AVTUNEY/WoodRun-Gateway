namespace WoodRun.Plugins.Logging.Syslog;

internal sealed record SyslogConfig
{
    public string LogLevel { get; init; } = SyslogSeverity.Default;

    public string SuccessfulSeverity { get; init; } = SyslogSeverity.Default;

    public string ClientErrorsSeverity { get; init; } = SyslogSeverity.Default;

    public string ServerErrorsSeverity { get; init; } = SyslogSeverity.Default;

    public string Facility { get; init; } = "user";
}
