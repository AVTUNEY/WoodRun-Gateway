namespace WoodRun.Pdk.Context;

internal sealed class RequestOverrides
{
    public string? Path { get; set; }

    public string? Query { get; set; }

    public string? Host { get; set; }

    public string? Scheme { get; set; }

    public string? TargetHost { get; set; }

    public int TargetPort { get; set; }
}
