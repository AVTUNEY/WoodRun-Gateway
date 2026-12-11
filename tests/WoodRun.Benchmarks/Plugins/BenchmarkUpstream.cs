using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Benchmarks.Plugins;

internal sealed class BenchmarkUpstream(WebApplication application, int port) : IAsyncDisposable
{
    public const string ChatPath = "/v1/chat/completions";

    private const string ChatCompletion = """{"choices":[{"finish_reason":"stop","index":0,"message":{"content":"The sum of 1 + 1 is 2.","role":"assistant"}}],"created":1701947430,"id":"chatcmpl-benchmark","model":"gpt-4-0613","object":"chat.completion","usage":{"completion_tokens":12,"prompt_tokens":25,"total_tokens":37}}""";

    public int Port { get; } = port;

    public static async Task<BenchmarkUpstream> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        application.Run(static context =>
        {
            context.Response.ContentType = "application/json";
            return context.Response.WriteAsync(context.Request.Path == ChatPath ? ChatCompletion : """{"ok":true}""");
        });
        await application.StartAsync();
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new BenchmarkUpstream(application, new Uri(address).Port);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();
}
