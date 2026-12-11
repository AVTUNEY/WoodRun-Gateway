using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Clients;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Requests;
using WoodRun.Pdk.Responses;

namespace WoodRun.Pdk.Context;

public sealed class PluginContext(HttpContext http, ConfigSnapshot snapshot, string requestId, IPAddress? clientIp)
{
    private Dictionary<string, object?>? _shared;
    private Dictionary<IPluginHandler, object?>? _pluginState;
    private List<Logging.SerializeValue>? _serializeEdits;

    public Tracing.Instrumentation.RequestSpans? Spans { get; internal set; }

    public HttpContext Http { get; } = http;

    public ConfigSnapshot Snapshot { get; } = snapshot;

    public string RequestId { get; } = requestId;

    public IPAddress? ClientIp { get; } = clientIp;

    public Route? Route { get; internal set; }

    public Service? Service { get; internal set; }

    public IReadOnlyDictionary<string, string>? UriCaptures { get; internal set; }

    public string? UpstreamUri => Overrides.Path ?? MatchedUpstreamUri;

    internal string? MatchedUpstreamUri { get; set; }

    public Consumer? Consumer { get; internal set; }

    public Credential? Credential { get; internal set; }

    public PluginPhase Phase { get; internal set; }

    public IDictionary<string, object?> Shared => _shared ??= new(StringComparer.Ordinal);

    public ClientRequest Request => new(this);

    public ServiceRequest ServiceRequest => new(this);

    public ClientResponse Response => new(this);

    public ServiceResponse ServiceResponse => new(this);

    public ClientInfo Client => new(this);

    public string ResponseSource => Unexpected ? Context.ResponseSource.Error
        : Exited ? Context.ResponseSource.Exit
        : Proxied ? Context.ResponseSource.Service
        : Context.ResponseSource.Error;

    internal PluginExit? Exit { get; set; }

    internal bool Exited { get; set; }

    internal bool HeaderFilterExited { get; set; }

    internal bool Proxied { get; set; }

    internal bool Unexpected { get; set; }

    internal RequestOverrides Overrides { get; } = new();

    internal System.Net.Http.Headers.HttpHeaders? UpstreamTrailers { get; set; }

    public bool IsBufferedProxying { get; internal set; }

    internal HttpResponseMessage? UpstreamResponse { get; set; }

    internal byte[]? BufferedBody { get; set; }

    public Logging.RequestLog Log { get; } = new();

    public IReadOnlyList<Logging.SerializeValue> SerializeEdits => _serializeEdits ?? [];

    public void SetSerializeValue(string key, JsonNode? value, Logging.SerializeMode mode = Logging.SerializeMode.Set) =>
        (_serializeEdits ??= []).Add(new Logging.SerializeValue(key, value, mode));

    public T? GetPluginState<T>(IPluginHandler plugin)
        where T : class => _pluginState?.GetValueOrDefault(plugin) as T;

    public void SetPluginState(IPluginHandler plugin, object? state) =>
        (_pluginState ??= new(ReferenceEqualityComparer.Instance))[plugin] = state;
}
