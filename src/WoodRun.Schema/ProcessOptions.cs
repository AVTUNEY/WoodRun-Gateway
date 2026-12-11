namespace WoodRun.Schema;

public sealed record ProcessOptions
{
    public static ProcessOptions Default { get; } = new();

    public bool Nulls { get; init; }

    public bool NoDefaults { get; init; }

    public bool HideShorthands { get; init; }

    public bool ShowWorkspaceId { get; init; }
}
