using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal sealed class LdapEchoUpstream(WebApplication application, int httpPort, int grpcPort) : IAsyncDisposable
{
    private const string GrpcContentType = "application/grpc";

    private static readonly byte[] _grpcReply = [0, 0, 0, 0, 14, 10, 12, .. "hello noname"u8];

    public int HttpPort { get; } = httpPort;

    public int GrpcPort { get; } = grpcPort;

    public static async Task<LdapEchoUpstream> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = HttpProtocols.Http1);
            kestrel.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = HttpProtocols.Http2);
        });
        var application = builder.Build();
        application.Run(HandleAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var ports = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses
            .Select(static address => new Uri(address).Port)
            .ToArray();
        return new LdapEchoUpstream(application, ports[0], ports[1]);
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

        await context.Request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
        var headers = context.Request.Headers.ToDictionary(static header => header.Key.ToLowerInvariant(), static header => header.Value.ToString(), StringComparer.Ordinal);
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new Dictionary<string, Dictionary<string, string>> { ["headers"] = headers }), context.RequestAborted);
    }
}
