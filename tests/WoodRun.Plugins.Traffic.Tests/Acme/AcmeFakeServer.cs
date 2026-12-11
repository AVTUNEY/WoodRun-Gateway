using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeServer : IAsyncDisposable
{
    public const string BadNonce = "urn:ietf:params:acme:error:badNonce";

    private readonly WebApplication _app;
    private readonly AcmeFakeHandlers _handlers;

    private AcmeFakeServer(WebApplication app, AcmeFakeHandlers handlers)
    {
        _app = app;
        _handlers = handlers;
    }

    public AcmeFakeLedger Ledger => _handlers.Ledger;

    public AcmeFakeAuthority Authority => _handlers.Authority;

    public AcmeFakeSettings Settings => _handlers.Settings;

    public string Origin { get; private set; } = "";

    public string DirectoryUrl => Origin + "/directory";

    public static async Task<AcmeFakeServer> StartAsync(AcmeFakeSettings? settings = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        var server = new AcmeFakeServer(app, new AcmeFakeHandlers(settings ?? new AcmeFakeSettings()));
        app.Run(server.HandleAsync);
        await app.StartAsync(TestContext.Current.CancellationToken);
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        server.Origin = address.TrimEnd('/');
        server._handlers.Origin = server.Origin;
        return server;
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
        _handlers.Dispose();
    }

    private async Task HandleAsync(HttpContext context)
    {
        var reply = context.Request.Method switch
        {
            "GET" when context.Request.Path == "/directory" => AcmeFakeReply.Json(200, _handlers.Directory()),
            "HEAD" or "GET" when context.Request.Path == "/nonce" => new AcmeFakeReply(200, "", "", []),
            "POST" => await PostAsync(context),
            _ => new AcmeFakeReply(404, "text/plain", "not found", []),
        };
        context.Response.StatusCode = reply.Status;
        context.Response.Headers["Replay-Nonce"] = Ledger.IssueNonce();
        context.Response.Headers.CacheControl = "no-store";
        foreach (var (name, value) in reply.Headers)
        {
            context.Response.Headers.Append(name, value);
        }

        if (reply.ContentType.Length > 0)
        {
            context.Response.ContentType = reply.ContentType;
        }

        if (context.Request.Method != "HEAD")
        {
            await context.Response.WriteAsync(reply.Body, Encoding.UTF8);
        }
    }

    private async Task<AcmeFakeReply> PostAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
        var jws = JsonNode.Parse(await reader.ReadToEndAsync())!.AsObject();
        var header = AcmeFakeJws.Header(jws);
        if (context.Request.ContentType != "application/jose+json")
        {
            return AcmeFakeReply.Problem("urn:ietf:params:acme:error:malformed", "wrong content type");
        }

        if (Settings.RejectNextNonces > 0 || !Ledger.UseNonce(header["nonce"]?.GetValue<string>()))
        {
            Settings.RejectNextNonces = Math.Max(0, Settings.RejectNextNonces - 1);
            return AcmeFakeReply.Problem(BadNonce, "JWS has an invalid anti-replay nonce");
        }

        if (header["url"]?.GetValue<string>() != Origin + context.Request.Path)
        {
            return AcmeFakeReply.Problem("urn:ietf:params:acme:error:unauthorized", "url mismatch");
        }

        return await _handlers.DispatchAsync(context.Request.Path.Value ?? "", header, jws);
    }
}
