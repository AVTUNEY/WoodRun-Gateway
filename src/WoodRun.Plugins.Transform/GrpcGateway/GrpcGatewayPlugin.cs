using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal sealed class GrpcGatewayPlugin(GrpcGatewayEndpoints? endpoints, ILogger logger) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, IBodyFilterPhase
{
    private const string AllowOrigin = "Access-Control-Allow-Origin";
    private const string ContentType = "Content-Type";
    private const string GrpcStatus = "grpc-status";
    private const string MissingProto = "transcoding requests require a .proto file defining the service";
    private const string TranscodeFailed = "failed to transcode .proto file ";
    private const string Preflight = "OK";

    private static readonly KeyValuePair<string, string>[] _corsHeaders =
    [
        new(ContentType, "application/json"),
        new(AllowOrigin, "*"),
        new("Access-Control-Allow-Methods", "GET,POST,PATCH,DELETE"),
        new("Access-Control-Allow-Headers", "content-type"),
    ];

    public async ValueTask AccessAsync(PluginContext context)
    {
        context.Response.SetHeader(AllowOrigin, "*");
        var method = context.Request.Method;
        if (HttpMethods.IsOptions(method))
        {
            context.Response.Exit(StatusCodes.Status200OK, Preflight, _corsHeaders);
            return;
        }

        if (endpoints is null)
        {
            Reject(context, MissingProto);
            return;
        }

        var schema = endpoints.Schema ?? throw new InvalidOperationException(endpoints.LoadError);
        var match = endpoints.Match(GrpcGatewayMethods.Lower(method), context.Request.Path);
        if (match.Endpoint is not { } endpoint)
        {
            Reject(context, string.Concat(TranscodeFailed, match.Error));
            return;
        }

        context.SetPluginState(this, endpoint);
        await TranscodeAsync(context, schema, endpoint, match.Payload!);
    }

    private async ValueTask TranscodeAsync(PluginContext context, Core.Protobuf.ProtoSchema schema, GrpcGatewayEndpoint endpoint, System.Text.Json.Nodes.JsonObject payload)
    {
        context.ServiceRequest.SetHeader(ContentType, "application/grpc");
        context.ServiceRequest.SetHeader("TE", "trailers");
        var body = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
        var (frame, error, encodeError) = GrpcGatewayPayload.Build(schema, endpoint, payload, body, context.Request.GetQuery());
        if (frame is null)
        {
            if (encodeError is not null)
            {
                GrpcGatewayLog.TranscodingFailed(logger, encodeError);
            }

            Reject(context, error!);
            return;
        }

        context.ServiceRequest.SetRawBody(frame);
        context.ServiceRequest.SetPath(endpoint.RewritePath);
        context.ServiceRequest.SetRawQuery("");
        context.ServiceRequest.SetMethod(HttpMethods.Post);
    }

    public void HeaderFilter(PluginContext context)
    {
        if (HttpMethods.IsOptions(context.Request.Method))
        {
            return;
        }

        if (context.GetPluginState<GrpcGatewayEndpoint>(this) is not null)
        {
            context.Response.SetHeader(ContentType, "application/json");
        }

        var grpcStatus = context.Response.GetHeader(GrpcStatus);
        if (!int.TryParse(grpcStatus, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out var status))
        {
            return;
        }

        if (!GrpcGatewayStatuses.TryMap(status, out var httpStatus))
        {
            GrpcGatewayLog.UnmappedStatus(logger, grpcStatus!);
            httpStatus = GrpcGatewayStatuses.Unmapped;
        }

        var response = context.Response;
        response.Status = httpStatus;
    }

    public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body)
    {
        if (context.GetPluginState<GrpcGatewayEndpoint>(this) is not { } endpoint || endpoints?.Schema is not { } schema)
        {
            return body;
        }

        return GrpcGatewayResponseBody.Transcode(schema, endpoint.OutputType, body, logger);
    }

    private void Reject(PluginContext context, string error)
    {
        GrpcGatewayLog.TranscodingFailed(logger, error);
        context.Response.Exit(StatusCodes.Status400BadRequest, error);
    }
}
