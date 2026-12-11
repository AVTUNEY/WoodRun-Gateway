namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal sealed record ResponseTransformerConfig
{
    public ResponseTransformerFields Remove { get; init; } = new();

    public ResponseTransformerFields Rename { get; init; } = new();

    public ResponseTransformerFields Replace { get; init; } = new();

    public ResponseTransformerFields Add { get; init; } = new();

    public ResponseTransformerFields Append { get; init; } = new();

    public bool TransformsBody => Remove.Json.Count + Rename.Json.Count + Replace.Json.Count + Add.Json.Count + Append.Json.Count > 0;
}
