using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal readonly record struct GrpcGatewayMatch(GrpcGatewayEndpoint? Endpoint, JsonObject? Payload, string? Error)
{
    public static GrpcGatewayMatch Failure(string error) => new(null, null, error);
}
