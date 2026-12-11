namespace WoodRun.Plugins.Traffic.RequestTermination;

internal sealed record RequestTerminationConfig
{
    public int StatusCode { get; init; } = 503;

    public string? Message { get; init; }

    public string? ContentType { get; init; }

    public string? Body { get; init; }

    public bool Echo { get; init; }

    public string? Trigger { get; init; }
}
