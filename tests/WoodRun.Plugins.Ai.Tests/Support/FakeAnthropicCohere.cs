using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal sealed class FakeAnthropicCohere(WebApplication application, int port, ConcurrentDictionary<string, RecordedRequest> requests) : IAsyncDisposable
{
    public string Url(string path) => $"http://127.0.0.1:{port}{path}";

    public RecordedRequest? Last(string path) => requests.GetValueOrDefault(path);

    public static Task<FakeAnthropicCohere> StartAnthropicAsync() => StartAsync(FakeAnthropicRoutes.ReplyAsync);

    public static Task<FakeAnthropicCohere> StartCohereAsync() => StartAsync(FakeCohereRoutes.ReplyAsync);

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task<FakeAnthropicCohere> StartAsync(Func<HttpContext, RecordedRequest, Task> reply)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        var requests = new ConcurrentDictionary<string, RecordedRequest>();
        application.Run(context => HandleAsync(context, requests, reply));
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new FakeAnthropicCohere(application, new Uri(address).Port, requests);
    }

    private static async Task HandleAsync(HttpContext context, ConcurrentDictionary<string, RecordedRequest> requests, Func<HttpContext, RecordedRequest, Task> reply)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var path = context.Request.Path.Value ?? "/";
        var headers = context.Request.Headers.ToDictionary(static pair => pair.Key.ToLowerInvariant(), static pair => pair.Value.ToString());
        var recorded = new RecordedRequest(path, context.Request.QueryString.Value ?? "", headers, body);
        requests[path] = recorded;
        context.Response.ContentType = "application/json";
        await reply(context, recorded);
    }
}
