using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinUpstream(WebApplication application, int port) : IAsyncDisposable
{
    private const string DelayPrefix = "/delay/";
    private const string StatusPrefix = "/status/";
    private const string GrpcContentType = "application/grpc";
    private const string HeaderSeparator = ", ";

    private static readonly byte[] _grpcReply = [0, 0, 0, 0, 14, 10, 12, .. "hello world!"u8];

    public int Port { get; } = port;

    public static Task<ZipkinUpstream> StartHttpAsync() => StartAsync(HttpProtocols.Http1);

    public static Task<ZipkinUpstream> StartGrpcAsync() => StartAsync(HttpProtocols.Http2);

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task<ZipkinUpstream> StartAsync(HttpProtocols protocols)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = protocols));
        var application = builder.Build();
        application.Run(HandleAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new ZipkinUpstream(application, new Uri(address).Port);
    }

    private static async Task HandleAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (context.Request.ContentType?.StartsWith(GrpcContentType, StringComparison.Ordinal) == true)
        {
            await ReplyGrpcAsync(context);
            return;
        }

        if (path.StartsWith(DelayPrefix, StringComparison.Ordinal))
        {
            await Task.Delay(TimeSpan.FromSeconds(int.Parse(path[DelayPrefix.Length..], CultureInfo.InvariantCulture)), context.RequestAborted);
        }

        if (path.StartsWith(StatusPrefix, StringComparison.Ordinal))
        {
            context.Response.StatusCode = int.Parse(path[StatusPrefix.Length..], CultureInfo.InvariantCulture);
        }

        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(Echo(context.Request).ToJsonString(), context.RequestAborted);
    }

    private static JsonObject Echo(HttpRequest request)
    {
        var headers = new JsonObject();
        foreach (var (name, values) in request.Headers)
        {
            headers[name.ToLowerInvariant()] = string.Join(HeaderSeparator, values.OfType<string>());
        }

        return new JsonObject { ["headers"] = headers };
    }

    private static async Task ReplyGrpcAsync(HttpContext context)
    {
        await context.Request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
        context.Response.ContentType = GrpcContentType;
        context.Response.AppendTrailer("grpc-status", "0");
        await context.Response.Body.WriteAsync(_grpcReply, context.RequestAborted);
    }
}
