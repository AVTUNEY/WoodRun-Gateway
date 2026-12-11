namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed record RequestTransformerConfig
{
    public string? HttpMethod { get; init; }

    public RequestTransformerFields Remove { get; init; } = new();

    public RequestTransformerFields Rename { get; init; } = new();

    public RequestTransformerFields Replace { get; init; } = new();

    public RequestTransformerFields Add { get; init; } = new();

    public RequestTransformerFields Append { get; init; } = new();
}
