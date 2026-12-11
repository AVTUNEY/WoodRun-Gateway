namespace WoodRun.Plugins.Logging.FileLog;

internal sealed record FileLogConfig
{
    public required string Path { get; init; }

    public bool Reopen { get; init; }
}
