using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class GrpcTargetUpstream(WebApplication application, int port) : IAsyncDisposable
{
    private const string GrpcContentType = "application/grpc";
    private const int FrameHeaderLength = 5;

    public int Port { get; } = port;

    public static Task<GrpcTargetUpstream> StartAsync() => StartAsync(HttpProtocols.Http2, HandleGrpcAsync);

    public static Task<GrpcTargetUpstream> StartEchoAsync() => StartAsync(HttpProtocols.Http1, HandleEchoAsync);

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task<GrpcTargetUpstream> StartAsync(HttpProtocols protocols, RequestDelegate handler)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = protocols));
        var application = builder.Build();
        application.Run(handler);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new GrpcTargetUpstream(application, new Uri(address).Port);
    }

    private static async Task HandleGrpcAsync(HttpContext context)
    {
        using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, context.RequestAborted);
        var body = buffer.ToArray();
        var path = context.Request.Path.Value ?? "/";
        context.Response.ContentType = GrpcContentType;
        var message = body.Length >= FrameHeaderLength ? body.AsSpan(FrameHeaderLength) : [];
        if (GrpcTargetServices.Reply(path, GrpcWireFields.Parse(message)) is not { } reply)
        {
            context.Response.Headers["grpc-status"] = "12";
            context.Response.Headers["grpc-message"] = GrpcTargetServices.UnknownMethodMessage(path);
            return;
        }

        context.Response.AppendTrailer("grpc-status", "0");
        await context.Response.Body.WriteAsync(GrpcWireWriter.Frame(reply), context.RequestAborted);
    }

    private static async Task HandleEchoAsync(HttpContext context)
    {
        await context.Request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
        context.Response.ContentType = GrpcContentType;
        context.Response.Headers["received-host"] = context.Request.Headers.Host.ToString();
        context.Response.Headers["received-te"] = context.Request.Headers.TE.ToString();
    }
}
