namespace WoodRun.Plugins.Traffic.Redirect;

internal sealed record RedirectConfig
{
    public int StatusCode { get; init; } = 301;

    public required string Location { get; init; }

    public bool KeepIncomingPath { get; init; }
}
