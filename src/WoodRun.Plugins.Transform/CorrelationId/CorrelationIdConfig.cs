namespace WoodRun.Plugins.Transform.CorrelationId;

internal sealed record CorrelationIdConfig
{
    public string? HeaderName { get; init; } = CorrelationIdSchema.DefaultHeaderName;

    public string Generator { get; init; } = CorrelationIdGenerators.UuidCounter;

    public bool EchoDownstream { get; init; }
}
