namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed record RequestTransformerFields
{
    public IReadOnlyList<string> Body { get; init; } = [];

    public IReadOnlyList<string> Headers { get; init; } = [];

    public IReadOnlyList<string> Querystring { get; init; } = [];

    public string? Uri { get; init; }
}
