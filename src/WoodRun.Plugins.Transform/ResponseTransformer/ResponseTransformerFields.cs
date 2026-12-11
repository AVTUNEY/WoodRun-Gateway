namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal sealed record ResponseTransformerFields
{
    public IReadOnlyList<string> Json { get; init; } = [];

    public IReadOnlyList<string> JsonTypes { get; init; } = [];

    public IReadOnlyList<string> Headers { get; init; } = [];
}
