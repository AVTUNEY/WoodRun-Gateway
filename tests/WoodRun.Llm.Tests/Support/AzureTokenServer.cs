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

internal sealed class AzureTokenServer(WebApplication application, int port, ConcurrentQueue<AzureTokenRequest> requests) : IAsyncDisposable
{
    public const string ImdsToken = "imds-token";
    public const string SecretToken = "secret-token";

    public string BaseUrl { get; } = $"http://127.0.0.1:{port}";

    public IReadOnlyList<AzureTokenRequest> Requests => [.. requests];

    public static async Task<AzureTokenServer> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        var requests = new ConcurrentQueue<AzureTokenRequest>();
        application.Run(context => ReplyAsync(context, requests));
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new AzureTokenServer(application, new Uri(address).Port, requests);
    }

    public async ValueTask DisposeAsync() => await application.DisposeAsync();

    private static async Task ReplyAsync(HttpContext context, ConcurrentQueue<AzureTokenRequest> requests)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var request = new AzureTokenRequest(context.Request.Method, context.Request.Path.Value ?? "", context.Request.QueryString.Value ?? "", context.Request.Headers["Metadata"].ToString(), body);
        requests.Enqueue(request);
        context.Response.ContentType = "application/json";
        var (status, answer) = request.Path switch
        {
            "/metadata/identity/oauth2/token" => (200, $$"""{"access_token":"{{ImdsToken}}","expires_in":"3600","token_type":"Bearer"}"""),
            "/tenant-1/oauth2/v2.0/token" => (200, $$"""{"access_token":"{{SecretToken}}","expires_in":3600,"token_type":"Bearer"}"""),
            _ => (400, """{"error":"invalid_request"}"""),
        };
        context.Response.StatusCode = status;
        await context.Response.WriteAsync(answer, context.RequestAborted);
    }
}
