using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal sealed class GrpcWebPlugin(GrpcWebConfig config, GrpcWebMethods? methods, ILogger logger) : IPluginHandler, IAccessPhase, IHeaderFilterPhase, IBodyFilterPhase
{
    private const string AllowOrigin = "Access-Control-Allow-Origin";
    private const string ContentType = "Content-Type";
    private const string Preflight = "OK";
    private const string UnexpectedError = "An unexpected error occurred";
    private const string DefaultGrpcStatus = "0";

    private readonly KeyValuePair<string, string>[] _corsHeaders =
    [
        new(ContentType, "application/grpc-web-text+proto"),
        new(AllowOrigin, config.AllowOriginHeader ?? GrpcWebSchema.DefaultAllowOrigin),
        new("Access-Control-Allow-Methods", "POST"),
        new("Access-Control-Allow-Headers", "content-type,x-grpc-web,x-user-agent"),
    ];

    public async ValueTask AccessAsync(PluginContext context)
    {
        if (config.AllowOriginHeader is { } allowOrigin)
        {
            context.Response.SetHeader(AllowOrigin, allowOrigin);
        }

        if (HttpMethods.IsOptions(context.Request.Method))
        {
            context.Response.Exit(StatusCodes.Status200OK, Preflight, _corsHeaders);
            return;
        }

        var (transcoder, error) = GrpcWebTranscoder.Create(context.Request.GetHeader(ContentType), MethodPath(context), methods);
        if (transcoder is null)
        {
            GrpcWebLog.TranscodingFailed(logger, error!);
            context.Response.Exit(StatusCodes.Status400BadRequest, error);
            return;
        }

        context.SetPluginState(this, transcoder);
        context.ServiceRequest.SetHeader(ContentType, "application/grpc");
        context.ServiceRequest.SetHeader("TE", "trailers");
        var (body, upstreamError) = transcoder.Upstream(await context.Request.GetRawBodyAsync(context.Http.RequestAborted));
        if (body is null)
        {
            GrpcWebLog.TranscodingFailed(logger, upstreamError!);
            context.Response.Error(StatusCodes.Status500InternalServerError, UnexpectedError);
            return;
        }

        context.ServiceRequest.SetRawBody(body);
    }

    private string MethodPath(PluginContext context)
    {
        if (config.PassStrippedPath != true)
        {
            return context.Request.Path;
        }

        var upstreamUri = context.UpstreamUri ?? context.Request.Path;
        context.ServiceRequest.SetPath(upstreamUri);
        return upstreamUri;
    }

    public void HeaderFilter(PluginContext context)
    {
        if (!HttpMethods.IsOptions(context.Request.Method) && context.GetPluginState<GrpcWebTranscoder>(this) is { MimeType: { } mimeType })
        {
            context.Response.SetHeader(ContentType, mimeType);
        }
    }

    public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body)
    {
        if (!HttpMethods.IsPost(context.Request.Method) || context.GetPluginState<GrpcWebTranscoder>(this) is not { } transcoder)
        {
            return body;
        }

        var (transcoded, error) = transcoder.Downstream(body);
        if (error is not null)
        {
            GrpcWebLog.DecodeFailed(logger, error);
            return body;
        }

        if (!transcoder.HasGrpcFraming)
        {
            return transcoded;
        }

        var status = context.Response.GetTrailer("grpc-status") ?? DefaultGrpcStatus;
        var trailer = transcoder.Trailer(status, context.Response.GetTrailer("grpc-message") ?? "");
        var output = new byte[transcoded.Length + trailer.Length];
        transcoded.Span.CopyTo(output);
        trailer.CopyTo(output.AsSpan(transcoded.Length));
        return output;
    }
}
