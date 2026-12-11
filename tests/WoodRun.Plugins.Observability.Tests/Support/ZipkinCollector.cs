using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal sealed class ZipkinCollector : IAsyncDisposable
{
    public const string SpansPath = "/api/v2/spans";

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _poll = TimeSpan.FromMilliseconds(20);

    private readonly Lock _lock = new();
    private readonly List<JsonObject> _spans = [];
    private WebApplication? _application;

    public string Endpoint { get; private set; } = "";

    public static async Task<ZipkinCollector> StartAsync()
    {
        var collector = new ZipkinCollector();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        application.Run(collector.CaptureAsync);
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        collector._application = application;
        collector.Endpoint = string.Concat(address.TrimEnd('/'), SpansPath);
        return collector;
    }

    public int Mark()
    {
        lock (_lock)
        {
            return _spans.Count;
        }
    }

    public Task<IReadOnlyList<JsonObject>> TraceAsync(string traceId, int count)
    {
        var normalized = ZipkinStoredSpans.TraceId(traceId);
        return WaitAsync(spans => [.. spans.Where(span => span["traceId"]!.GetValue<string>() == normalized)], count);
    }

    public Task<IReadOnlyList<JsonObject>> ServiceTraceAsync(string serviceName, int count, int since) =>
        WaitAsync(spans => ServiceTrace([.. spans.Skip(since)], serviceName.ToLowerInvariant()), count);

    public Task<IReadOnlyList<JsonObject>> ServiceSpansAsync(string serviceName, int count, int since) =>
        WaitAsync(spans => [.. spans.Skip(since).GroupBy(static span => span["traceId"]!.GetValue<string>()).Where(trace => HasRemoteService(trace, serviceName.ToLowerInvariant())).SelectMany(static trace => trace)], count);

    public async ValueTask DisposeAsync()
    {
        if (_application is not null)
        {
            await _application.DisposeAsync();
        }
    }

    private static List<JsonObject> ServiceTrace(List<JsonObject> spans, string serviceName)
    {
        var trace = spans.GroupBy(static span => span["traceId"]!.GetValue<string>()).LastOrDefault(group => HasRemoteService(group, serviceName));
        return trace is null ? [] : [.. trace];
    }

    private static bool HasRemoteService(IEnumerable<JsonObject> trace, string serviceName) =>
        trace.Any(span => span["remoteEndpoint"]?["serviceName"]?.GetValue<string>() == serviceName);

    private async Task<IReadOnlyList<JsonObject>> WaitAsync(Func<List<JsonObject>, List<JsonObject>> select, int count)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(_timeout);
        var found = new List<JsonObject>();
        while (!timeout.IsCancellationRequested)
        {
            lock (_lock)
            {
                found = select(_spans);
            }

            if (found.Count == count)
            {
                return found;
            }

            await Task.Delay(_poll, CancellationToken.None);
        }

        throw new TimeoutException($"expected {count} spans, found {found.Count}");
    }

    private async Task CaptureAsync(HttpContext context)
    {
        var body = await JsonNode.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
        lock (_lock)
        {
            foreach (var span in body!.AsArray())
            {
                _spans.Add(ZipkinStoredSpans.Normalize(span!.AsObject()));
            }
        }

        context.Response.StatusCode = StatusCodes.Status202Accepted;
    }
}
