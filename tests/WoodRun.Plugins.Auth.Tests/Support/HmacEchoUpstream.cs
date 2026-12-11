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

namespace WoodRun.Plugins.Auth.Tests.Support;

internal sealed class HmacEchoUpstream(WebApplication application, int port) : IAsyncDisposable
{
    private const string GrpcContentType = "application/grpc";

    private static readonly byte[] _grpcReply = [0, 0, 0, 0, 14, 10, 12, .. "hello noname"u8];

    public int Port { get; } = port;

    public static Task<HmacEchoUpstream> StartHttpAsync() => StartAsync(HttpProtocols.Http1);

    public static Task<HmacEchoUpstream> StartGrpcAsync() => StartAsync(HttpProtocols.Http2);

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task<HmacEchoUpstream> StartAsync(HttpProtocols protocols)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = protocols));
        var application = builder.Build();
        application.Run(HandleAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new HmacEchoUpstream(application, new Uri(address).Port);
    }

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

        var echo = new JsonObject
        {
            ["headers"] = Headers(context.Request.Headers),
            ["uri_args"] = Arguments(context.Request.Query),
            ["vars"] = new JsonObject { ["uri"] = context.Request.Path.Value },
        };
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(echo.ToJsonString(), context.RequestAborted);
    }

    private static JsonObject Headers(IHeaderDictionary headers)
    {
        var result = new JsonObject();
        foreach (var (name, values) in headers)
        {
            result[name.ToLowerInvariant()] = values.ToString();
        }

        return result;
    }

    private static JsonObject Arguments(IQueryCollection query)
    {
        var result = new JsonObject();
        foreach (var (name, values) in query)
        {
            result[name] = values.Count == 1 ? values[0] : new JsonArray([.. values.Select(static value => (JsonNode?)value)]);
        }

        return result;
    }
}
