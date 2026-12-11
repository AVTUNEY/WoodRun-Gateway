using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;
using WoodRun.Admin.Paging;

namespace WoodRun.Admin.Clustering;

internal sealed class ClusteringEndpoints(GatewayNode node)
{
    public const string Segment = "clustering";

    private const string ControlPlaneRole = "control_plane";
    private const string DataPlanesEntity = "clustering_data_planes";
    private const string DataPlanesSegment = "data-planes";
    private const string StatusSegment = "status";
    private const string NotControlPlane = "this endpoint is only available when WoodRun is configured to run as Control Plane for the cluster";
    private const string DeprecationHeader = "Deprecation";
    private const int ReadBatchSize = 1000;

    private static readonly string[] _statusFields = ["config_hash", "hostname", "ip", "last_seen"];

    public Task HandleAsync(HttpContext context, string[] segments) => segments switch
    {
        [Segment, DataPlanesSegment] => Get(context, DataPlanesAsync),
        [Segment, StatusSegment] => Get(context, StatusAsync),
        _ => AdminResponse.NotFoundAsync(context),
    };

    private Task Get(HttpContext context, Func<HttpContext, Task> handler) =>
        new MethodTable().On(HttpMethods.Get, http => node.Info.Role == ControlPlaneRole
            ? handler(http)
            : AdminResponse.MessageAsync(http, StatusCodes.Status400BadRequest, NotControlPlane)).DispatchAsync(context);

    private async Task DataPlanesAsync(HttpContext context)
    {
        var entity = Entity();
        var (query, error) = PageQuery.Parse(RequestArguments.Uri(context, entity.Schema), entity);
        var page = error is null ? await node.Store.PageAsync(entity, query!, null, context.RequestAborted) : default;
        if ((error ?? page.Error) is { } failure)
        {
            await AdminResponse.ErrorAsync(context, failure);
            return;
        }

        var next = PageBody.CollectionNext(entity.CollectionName, page.Value!.Offset, query!);
        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, PageBody.Create(page.Value.Rows, page.Value.Offset, next));
    }

    private async Task StatusAsync(HttpContext context)
    {
        var entity = Entity();
        var data = new JsonObject();
        string? offset = null;
        do
        {
            var page = await node.Store.PageAsync(entity, new PageQuery { Size = ReadBatchSize, OffsetText = offset }, null, context.RequestAborted);
            if (page.Error is not null)
            {
                await AdminResponse.UnexpectedAsync(context);
                return;
            }

            foreach (var row in page.Value!.Rows)
            {
                data[row["id"]!.ToString()] = new JsonObject(_statusFields.Select(field => KeyValuePair.Create(field, row[field]?.DeepClone())));
            }

            offset = page.Value.Offset;
        }
        while (offset is not null);

        context.Response.Headers[DeprecationHeader] = "true";
        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, data);
    }

    private AdminEntity Entity() => new(node.Loader.Entities.Get(DataPlanesEntity)!);
}
