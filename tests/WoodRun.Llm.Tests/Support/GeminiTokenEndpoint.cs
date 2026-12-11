using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Llm.Tests.Support;

internal sealed class GeminiTokenEndpoint(WebApplication application, string url, ConcurrentQueue<string> forms) : IAsyncDisposable
{
    public string Url { get; } = url;

    public ConcurrentQueue<string> Forms { get; } = forms;

    public static async Task<GeminiTokenEndpoint> StartAsync(int expiresIn = 3600)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        var forms = new ConcurrentQueue<string>();
        application.Run(async context =>
        {
            using var reader = new StreamReader(context.Request.Body);
            forms.Enqueue(await reader.ReadToEndAsync(context.RequestAborted));
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync($$"""{"access_token":"token-{{forms.Count}}","expires_in":{{expiresIn}},"token_type":"Bearer"}""", context.RequestAborted);
        });
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new GeminiTokenEndpoint(application, address + "/token", forms);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();
}
