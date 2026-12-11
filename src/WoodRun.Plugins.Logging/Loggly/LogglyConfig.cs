using WoodRun.Plugins.Logging.Syslog;

namespace WoodRun.Plugins.Logging.Loggly;

internal sealed record LogglyConfig
{
    public string Host { get; init; } = "logs-01.loggly.com";

    public int Port { get; init; } = 514;

    public required string Key { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [LogglySchema.DefaultTag];

    public string LogLevel { get; init; } = SyslogSeverity.Default;

    public string SuccessfulSeverity { get; init; } = SyslogSeverity.Default;

    public string ClientErrorsSeverity { get; init; } = SyslogSeverity.Default;

    public string ServerErrorsSeverity { get; init; } = SyslogSeverity.Default;

    public double Timeout { get; init; } = 10000;
}
