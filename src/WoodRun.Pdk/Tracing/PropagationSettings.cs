namespace WoodRun.Pdk.Tracing;

public sealed record PropagationSettings
{
    public IReadOnlyList<string>? Extract { get; init; }

    public IReadOnlyList<string>? Clear { get; init; }

    public IReadOnlyList<string>? Inject { get; init; }

    public string DefaultFormat { get; init; } = TraceFormats.W3c;

    public PropagationSettings WithHeaderType(string? headerType)
    {
        if (Extract is not null || Clear is not null || Inject is not null || headerType is null)
        {
            return this;
        }

        return headerType switch
        {
            TraceFormats.Preserve => this with { Extract = TraceFormats.Extractors, Inject = [TraceFormats.Preserve] },
            TraceFormats.Ignore => this with { Inject = [DefaultFormat] },
            _ => this with { Extract = TraceFormats.Extractors, Inject = [TraceFormats.Preserve, headerType] },
        };
    }
}
