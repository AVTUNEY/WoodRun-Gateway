namespace WoodRun.Schema.Definitions;

public sealed record Transformation
{
    public IReadOnlyList<string>? Input { get; init; }

    public IReadOnlyList<string>? Needs { get; init; }

    public TransformFunction? OnWrite { get; init; }

    public TransformFunction? OnRead { get; init; }

    public bool UsesFieldArguments => Input is not null || Needs is not null;
}
