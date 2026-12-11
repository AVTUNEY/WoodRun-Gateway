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

internal sealed class FakeBedrock(WebApplication application, int port, ConcurrentDictionary<string, RecordedRequest> requests) : IAsyncDisposable
{
    public const string FunctionsPath = "/bedrock/llm/v1/chat/functions/good";

    public string Url(string path) => $"http://127.0.0.1:{port}{path}";

    public RecordedRequest? Last(string path) => requests.GetValueOrDefault(path);

    public static async Task<FakeBedrock> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        var requests = new ConcurrentDictionary<string, RecordedRequest>();
        application.Run(context => HandleAsync(context, requests));
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new FakeBedrock(application, new Uri(address).Port, requests);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task HandleAsync(HttpContext context, ConcurrentDictionary<string, RecordedRequest> requests)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var path = context.Request.Path.Value ?? "/";
        var headers = context.Request.Headers.ToDictionary(static pair => pair.Key.ToLowerInvariant(), static pair => pair.Value.ToString());
        requests[path] = new RecordedRequest(path, context.Request.QueryString.Value ?? "", headers, body);
        if (path != FunctionsPath)
        {
            await FakeOpenAiRoutes.FileAsync(context, 404, null);
            return;
        }

        context.Response.StatusCode = 200;
        context.Response.ContentType = "application/vnd.amazon.eventstream";
        var chunks = new List<byte>();
        for (var index = 1; index <= 3; index++)
        {
            chunks.AddRange(Convert.FromBase64String(AiFixtures.Text($"bedrock/chunks/chunk-{index}.txt").Trim()));
        }

        await context.Response.Body.WriteAsync(chunks.ToArray(), context.RequestAborted);
    }
}
