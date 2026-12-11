using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using WoodRun.Host.Hosting;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class PluginTestBed : IAsyncDisposable
{
    private const string LoadedPlugins = "bundled,first,second,test-exit,test-auth,test-upper";

    private PluginTestBed(TestUpstream upstream, TestGateway gateway, Journal journal)
    {
        Upstream = upstream;
        Gateway = gateway;
        Journal = journal;
    }

    public TestUpstream Upstream { get; }

    public TestGateway Gateway { get; }

    public Journal Journal { get; }

    public HttpClient Proxy => Gateway.Proxy;

    public static async Task<PluginTestBed> StartAsync(Func<int, string> config)
    {
        var journal = new Journal();
        var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, tls: false, static app => app.Run(EchoAsync));
        var plugins = new GatewayPlugins(
        [
            new RecordingPluginDefinition("first", 900, journal),
            new RecordingPluginDefinition("second", 700, journal),
            new ExitPluginDefinition(),
            new AuthPluginDefinition(),
            new UpperPluginDefinition(),
        ]);
        var gateway = await TestGateway.StartAsync(config(upstream.Port), plugins: plugins, loadedPlugins: LoadedPlugins);
        return new PluginTestBed(upstream, gateway, journal);
    }

    public static async Task<PluginTestBed> StartBundledAsync(Func<int, string> config)
    {
        var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, tls: false, static app => app.Run(EchoAsync));
        var gateway = await TestGateway.StartAsync(config(upstream.Port));
        return new PluginTestBed(upstream, gateway, new Journal());
    }

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await Upstream.DisposeAsync();
    }

    private static Task EchoAsync(HttpContext context)
    {
        var headers = new JsonObject();
        foreach (var (name, values) in context.Request.Headers)
        {
            headers[name.ToLowerInvariant()] = values.ToString();
        }

        var body = new JsonObject { ["path"] = context.Request.Path.Value + context.Request.QueryString.Value, ["headers"] = headers };
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(body.ToJsonString());
    }
}
