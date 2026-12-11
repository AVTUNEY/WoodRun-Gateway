namespace WoodRun.Schema.Typedefs;

internal sealed record PathCheck(string? Error, PathErrorKind Kind)
{
    public static PathCheck Ok { get; } = new(null, PathErrorKind.None);
}
