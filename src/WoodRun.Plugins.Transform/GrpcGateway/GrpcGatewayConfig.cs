namespace WoodRun.Plugins.Transform.GrpcGateway;

internal sealed record GrpcGatewayConfig
{
    public string? Proto { get; init; }
}
