namespace WoodRun.Declarative.Export;

public sealed record ExportOptions
{
    public static ExportOptions File { get; } = new() { SkipWorkspaces = true, SkipDisabledEntities = false };

    public static ExportOptions Table { get; } = new() { SkipWorkspaces = false, SkipDisabledEntities = true };

    public bool SkipWorkspaces { get; init; }

    public bool SkipDisabledEntities { get; init; }
}
