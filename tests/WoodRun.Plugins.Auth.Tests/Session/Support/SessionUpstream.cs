using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal sealed class SessionUpstream(WebApplication application, int port) : IAsyncDisposable
{
    private const string StatusPrefix = "/status/";
    private const string SetCookiePath = "/set-cookie";
    public const string UpstreamCookie = "upstream=1; Path=/";

    public int Port { get; } = port;

    public static async Task<SessionUpstream> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(static kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        application.Run(EchoAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new SessionUpstream(application, new Uri(address).Port);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static Task EchoAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (path.StartsWith(StatusPrefix, StringComparison.Ordinal))
        {
            context.Response.StatusCode = int.Parse(path[StatusPrefix.Length..], CultureInfo.InvariantCulture);
        }

        if (path == SetCookiePath)
        {
            context.Response.Headers.SetCookie = UpstreamCookie;
        }

        var headers = new JsonObject();
        foreach (var (name, values) in context.Request.Headers)
        {
            headers[name.ToLowerInvariant()] = values.ToString();
        }

        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(new JsonObject { ["path"] = path, ["headers"] = headers }.ToJsonString());
    }
}
