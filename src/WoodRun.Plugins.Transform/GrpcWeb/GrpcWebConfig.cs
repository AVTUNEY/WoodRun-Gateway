namespace WoodRun.Plugins.Transform.GrpcWeb;

internal sealed record GrpcWebConfig
{
    public string? Proto { get; init; }

    public bool? PassStrippedPath { get; init; }

    public string? AllowOriginHeader { get; init; } = GrpcWebSchema.DefaultAllowOrigin;
}
