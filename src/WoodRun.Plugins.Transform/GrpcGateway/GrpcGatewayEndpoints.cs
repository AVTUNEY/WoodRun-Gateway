using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Protobuf;
using WoodRun.Schema.Errors;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal sealed class GrpcGatewayEndpoints
{
    private const string HttpRuleOption = "google.api.http";
    private const string AdditionalBindings = "additional_bindings";
    private const string BodyKey = "body";
    private const string MissingPackage = "nil";

    private static readonly HashSet<string> _httpMethods = new(["get", "post", "put", "patch", "delete"], StringComparer.Ordinal);

    private readonly Dictionary<string, List<GrpcGatewayEndpoint>> _byMethod = new(StringComparer.Ordinal);

    private GrpcGatewayEndpoints(ProtoSchema? schema, string? loadError)
    {
        Schema = schema;
        LoadError = loadError;
    }

    public ProtoSchema? Schema { get; }

    public string? LoadError { get; }

    public static GrpcGatewayEndpoints Load(string proto)
    {
        var loaded = ProtoLoader.Load(proto);
        var endpoints = new GrpcGatewayEndpoints(loaded.Schema, loaded.Error);
        foreach (var method in loaded.Schema?.Methods ?? [])
        {
            if (method.Options[HttpRuleOption] is not JsonObject rule)
            {
                continue;
            }

            endpoints.AddBindings(rule, method);
            if (rule[AdditionalBindings] is JsonObject additional)
            {
                endpoints.AddBindings(additional, method);
            }
        }

        return endpoints;
    }

    public GrpcGatewayMatch Match(string method, string path)
    {
        if (!_byMethod.TryGetValue(method, out var endpoints))
        {
            return GrpcGatewayMatch.Failure(string.Concat("Unknown method ", LuaPrettyText.Quote(method)));
        }

        foreach (var endpoint in endpoints)
        {
            if (endpoint.Pattern is not { } pattern)
            {
                return GrpcGatewayMatch.Failure(string.Concat("Cannot match path ", LuaPrettyText.Quote(endpoint.PatternError!)));
            }

            var match = pattern.Match(path);
            if (match.Success)
            {
                return new GrpcGatewayMatch(endpoint, Variables(endpoint, match), null);
            }
        }

        return GrpcGatewayMatch.Failure(string.Concat("Unknown path ", LuaPrettyText.Quote(path)));
    }

    private static JsonObject Variables(GrpcGatewayEndpoint endpoint, System.Text.RegularExpressions.Match match)
    {
        var payload = new JsonObject();
        for (var index = 0; index < endpoint.VariableNames.Count; index++)
        {
            var group = match.Groups[index + 1];
            if (group.Success)
            {
                payload[endpoint.VariableNames[index]] = GrpcGatewayByteStrings.From(group.Value);
            }
        }

        return payload;
    }

    private void AddBindings(JsonObject binding, ProtoRpcMethod method)
    {
        var body = binding[BodyKey] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
        foreach (var (key, path) in binding)
        {
            var httpMethod = key.ToLowerInvariant();
            if (!_httpMethods.Contains(httpMethod) || path is not JsonValue template || template.GetValueKind() != JsonValueKind.String)
            {
                continue;
            }

            var (pattern, error, names) = GrpcGatewayPathTemplate.Compile(template.GetValue<string>());
            var rewritePath = $"/{method.Package ?? MissingPackage}.{method.Service}/{method.Name}";
            if (!_byMethod.TryGetValue(httpMethod, out var endpoints))
            {
                endpoints = [];
                _byMethod[httpMethod] = endpoints;
            }

            endpoints.Add(new GrpcGatewayEndpoint(pattern, error, names, rewritePath, method.InputType, method.OutputType, body));
        }
    }
}
