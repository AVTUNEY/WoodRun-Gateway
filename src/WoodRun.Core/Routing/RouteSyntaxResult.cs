namespace WoodRun.Core.Routing;

public sealed record RouteSyntaxResult(IReadOnlyList<string> Fields, string? Error)
{
    public static RouteSyntaxResult NoFields { get; } = new([], null);

    public bool IsValid => Error is null;

    public static RouteSyntaxResult Fail(string error) => new([], error);
}
