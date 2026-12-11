using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class WebhooksEchoUpstream(WebApplication application, int port) : IAsyncDisposable
{
    public int Port { get; } = port;

    public static async Task<WebhooksEchoUpstream> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        application.Run(EchoBodyAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new WebhooksEchoUpstream(application, new Uri(address).Port);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task EchoBodyAsync(HttpContext context)
    {
        context.Response.ContentType = "text/plain";
        await context.Request.Body.CopyToAsync(context.Response.Body, context.RequestAborted);
    }
}
