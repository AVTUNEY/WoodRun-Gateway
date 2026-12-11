using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal sealed record GrpcGatewayEndpoint(
    Regex? Pattern,
    string? PatternError,
    IReadOnlyList<string> VariableNames,
    string RewritePath,
    string InputType,
    string OutputType,
    string? BodyVariable);
