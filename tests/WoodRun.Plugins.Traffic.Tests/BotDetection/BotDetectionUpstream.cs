using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

internal sealed class BotDetectionUpstream(WebApplication application, int httpPort, int grpcPort) : IAsyncDisposable
{
    private const string GrpcContentType = "application/grpc";

    private static readonly byte[] _grpcReply = [0, 0, 0, 0, 14, 10, 12, .. "hello world!"u8];

    public int HttpPort { get; } = httpPort;

    public int GrpcPort { get; } = grpcPort;

    public static async Task<BotDetectionUpstream> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(static kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, 0, static listen => listen.Protocols = HttpProtocols.Http1);
            kestrel.Listen(IPAddress.Loopback, 0, static listen => listen.Protocols = HttpProtocols.Http2);
        });
        var application = builder.Build();
        application.Run(HandleAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var ports = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Select(static address => new Uri(address).Port).ToArray();
        return new BotDetectionUpstream(application, ports[0], ports[1]);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task HandleAsync(HttpContext context)
    {
        if (context.Request.ContentType?.StartsWith(GrpcContentType, StringComparison.Ordinal) == true)
        {
            await context.Request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
            context.Response.ContentType = GrpcContentType;
            context.Response.AppendTrailer("grpc-status", "0");
            await context.Response.Body.WriteAsync(_grpcReply, context.RequestAborted);
            return;
        }

        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("""{"ok":true}""", context.RequestAborted);
    }
}
