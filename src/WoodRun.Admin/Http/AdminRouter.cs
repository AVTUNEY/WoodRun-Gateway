using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Configuration;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Node;
using WoodRun.Admin.Status;

namespace WoodRun.Admin.Http;

internal sealed class AdminRouter(GatewayNode node)
{
    private readonly RootEndpoint _root = new(node);
    private readonly StatusEndpoint _status = new(node);
    private readonly ConfigEndpoint _config = new(node);
    private readonly EntityEndpoints _entities = new(node);
    private readonly Schemas.SchemaEndpoints _schemas = new(node);
    private readonly Clustering.ClusteringEndpoints _clustering = new(node);

    public Task RouteAsync(HttpContext context) => Extension(context, admin: true) ?? RawPath.Segments(context) switch
    {
        [] => _root.HandleAsync(context),
        ["status"] => _status.HandleAsync(context),
        ["config"] => _config.HandleAsync(context),
        [Clustering.ClusteringEndpoints.Segment, _] segments => _clustering.HandleAsync(context, segments),
        ["endpoints"] => new MethodTable().On(HttpMethods.Get, EndpointsAsync).DispatchAsync(context),
        ["schemas", ..] and { Length: 2 or 3 } segments => _schemas.HandleAsync(context, segments),
        ["plugins", "schema", var name] => _schemas.PluginConfigAsync(context, Uri.UnescapeDataString(name)),
        var segments => _entities.HandleAsync(context, segments),
    };

    public Task RouteStatusAsync(HttpContext context) => Extension(context, admin: false) ?? RawPath.Segments(context) switch
    {
        ["status"] => _status.HandleAsync(context),
        ["status", "ready"] => _status.HandleReadyAsync(context),
        _ => AdminResponse.NotFoundAsync(context),
    };

    private Task EndpointsAsync(HttpContext context)
    {
        var paths = EndpointList.For(node).Select(static path => (System.Text.Json.Nodes.JsonNode?)System.Text.Json.Nodes.JsonValue.Create(path));
        return AdminResponse.JsonAsync(context, StatusCodes.Status200OK, new System.Text.Json.Nodes.JsonObject { ["data"] = new System.Text.Json.Nodes.JsonArray([.. paths]) });
    }

    private Task? Extension(HttpContext context, bool admin)
    {
        var segments = RawPath.Segments(context);
        var pathMatched = false;
        foreach (var endpoint in node.Extensions)
        {
            if (!(admin ? endpoint.OnAdmin : endpoint.OnStatus) || !ExtensionPath.TryMatch(endpoint.Path, segments, out var parameters))
            {
                continue;
            }

            pathMatched = true;
            if (string.Equals(endpoint.Method, context.Request.Method, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var (name, value) in parameters ?? [])
                {
                    context.Request.RouteValues[name] = value;
                }

                return endpoint.Handler(context);
            }
        }

        return pathMatched ? AdminResponse.MethodNotAllowedAsync(context) : null;
    }
}
