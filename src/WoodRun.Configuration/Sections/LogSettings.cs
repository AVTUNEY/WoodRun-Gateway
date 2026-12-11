using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record LogSettings
{
    public required string Level { get; init; }

    public string? ProxyAccessLog { get; init; }

    public string? ProxyErrorLog { get; init; }

    public string? ProxyStreamAccessLog { get; init; }

    public string? ProxyStreamErrorLog { get; init; }

    public string? AdminAccessLog { get; init; }

    public string? AdminErrorLog { get; init; }

    public string? StatusAccessLog { get; init; }

    public string? StatusErrorLog { get; init; }

    internal static LogSettings From(ConfigurationTable values) => new()
    {
        Level = values.GetString("log_level") ?? string.Empty,
        ProxyAccessLog = values.GetString("proxy_access_log"),
        ProxyErrorLog = values.GetString("proxy_error_log"),
        ProxyStreamAccessLog = values.GetString("proxy_stream_access_log"),
        ProxyStreamErrorLog = values.GetString("proxy_stream_error_log"),
        AdminAccessLog = values.GetString("admin_access_log"),
        AdminErrorLog = values.GetString("admin_error_log"),
        StatusAccessLog = values.GetString("status_access_log"),
        StatusErrorLog = values.GetString("status_error_log"),
    };
}
