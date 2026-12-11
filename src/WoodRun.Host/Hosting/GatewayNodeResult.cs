using WoodRun.Admin.Node;

namespace WoodRun.Host.Hosting;

public sealed record GatewayNodeResult
{
    public GatewayNode? Node { get; private init; }

    public string? Error { get; private init; }

    public static GatewayNodeResult Success(GatewayNode node) => new() { Node = node };

    public static GatewayNodeResult Failure(string error) => new() { Error = error };
}
