using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal sealed class FakeGemini(WebApplication application, int port, ConcurrentDictionary<string, RecordedRequest> requests) : IAsyncDisposable
{
    public const string ChatPath = "/v1/chat/completions";
    public const string FunctionsPath = "/gemini/llm/v1/chat/functions/good";

    public string Url(string path) => $"http://127.0.0.1:{port}{path}";

    public RecordedRequest? Last(string path) => requests.GetValueOrDefault(path);

    public static async Task<FakeGemini> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        var requests = new ConcurrentDictionary<string, RecordedRequest>();
        application.Run(context => HandleAsync(context, requests));
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new FakeGemini(application, new Uri(address).Port, requests);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task HandleAsync(HttpContext context, ConcurrentDictionary<string, RecordedRequest> requests)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var path = context.Request.Path.Value ?? "/";
        var headers = context.Request.Headers.ToDictionary(static pair => pair.Key.ToLowerInvariant(), static pair => pair.Value.ToString());
        var recorded = new RecordedRequest(path, context.Request.QueryString.Value ?? "", headers, body);
        requests[path] = recorded;
        context.Response.ContentType = "application/json";
        await (path switch
        {
            ChatPath => ChatAsync(context, recorded),
            FunctionsPath => StreamAsync(context),
            _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
        });
    }

    private static Task ChatAsync(HttpContext context, RecordedRequest request) =>
        request.Headers.GetValueOrDefault("authorization") == "Bearer gemini-key"
            ? FakeOpenAiRoutes.FileAsync(context, 200, "gemini/llm-v1-chat/responses/good.json")
            : FakeOpenAiRoutes.FileAsync(context, 200, null);

    private static async Task StreamAsync(HttpContext context)
    {
        context.Response.StatusCode = 200;
        var chunks = new StringBuilder();
        for (var index = 1; index <= 3; index++)
        {
            chunks.Append(AiFixtures.Text($"gemini/llm-v1-chat/streams/function-call-{index}.txt")).Append("\n\n");
        }

        await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(chunks.ToString()), context.RequestAborted);
    }
}
