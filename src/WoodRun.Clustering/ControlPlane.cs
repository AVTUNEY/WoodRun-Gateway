using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Clustering.Hashing;
using WoodRun.Core.Tools;

namespace WoodRun.Clustering;

public sealed class ControlPlane(ControlPlaneOptions options, Func<CancellationToken, Task<JsonObject?>> export, IDataPlaneRegistry registry, TimeProvider time, Action<string> warn) : IAsyncDisposable
{
    private const string PluginsField = "plugins";
    private const string NameField = "name";
    private const string VersionField = "version";
    private const string LabelsField = "labels";

    private readonly ConcurrentDictionary<ControlPlaneSession, byte> _sessions = new();
    private readonly SemaphoreSlim _pushRequested = new(0, 1);
    private readonly CancellationTokenSource _stopping = new();
    private Task _loop = Task.CompletedTask;
    private PushPayload? _payload;

    public PushPayload? Current => Volatile.Read(ref _payload);

    public void Start() => _loop = PushLoopAsync(_stopping.Token);

    public void RequestPush()
    {
        if (_pushRequested.CurrentCount == 0)
        {
            _pushRequested.Release();
        }
    }

    public async Task HandleAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var query = context.Request.Query;
        var id = query[ClusterProtocol.NodeIdArgument].ToString();
        var hostname = query[ClusterProtocol.NodeHostnameArgument].ToString();
        if (!Guid.TryParse(id, out _) || HostAddresses.Normalize(hostname).Host is null || !context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var socket = new MessageSocket(await context.WebSockets.AcceptWebSocketAsync(), options.MaxPayload);
        var record = new DataPlaneRecord
        {
            Id = id,
            Hostname = hostname,
            Ip = context.Connection.RemoteIpAddress?.ToString() ?? "",
            Version = query[ClusterProtocol.NodeVersionArgument].ToString(),
            LastSeen = time.GetUtcNow().ToUnixTimeSeconds(),
            CertificateExpiry = context.Connection.ClientCertificate?.NotAfter is { } expiry ? new DateTimeOffset(expiry).ToUnixTimeSeconds() : null,
        };
        await ServeAsync(socket, record, context.RequestAborted);
        await socket.CloseAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stopping.Dispose();
        _pushRequested.Dispose();
    }

    private async Task ServeAsync(MessageSocket socket, DataPlaneRecord record, CancellationToken cancellationToken)
    {
        var info = await socket.ReceiveAsync(ClusterProtocol.HandshakeTimeout, cancellationToken);
        if (info is null || ClusterProtocol.TypeOf(info) != ClusterProtocol.BasicInfoType || info[PluginsField] is not JsonArray plugins)
        {
            warn($"[clustering] invalid basic info from data plane {record.Id}");
            return;
        }

        record = record with { Labels = info[LabelsField] as JsonObject };
        var (versionError, status) = VersionCompatibility.CheckVersion(options.Version, record.Version);
        if (versionError is not null)
        {
            warn($"[clustering] {versionError}");
            await registry.RecordAsync(record with { SyncStatus = status }, cancellationToken);
            return;
        }

        var session = new ControlPlaneSession(socket, record with { SyncStatus = status }, PluginMap(plugins), options, registry, time);
        _sessions[session] = 0;
        try
        {
            await registry.RecordAsync(record with { SyncStatus = status }, cancellationToken);
            await EnsurePayloadAsync(cancellationToken);
            await session.RunAsync(() => Current, cancellationToken);
        }
        finally
        {
            _sessions.TryRemove(session, out _);
        }
    }

    private async Task PushLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await _pushRequested.WaitAsync(cancellationToken);
            if (await ExportAsync(cancellationToken) is not { } payload)
            {
                continue;
            }

            foreach (var session in _sessions.Keys)
            {
                await session.SendAsync(payload, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }

            await Task.Delay(options.PushDelay, time, cancellationToken);
        }
    }

    private async Task EnsurePayloadAsync(CancellationToken cancellationToken)
    {
        if (Current is null)
        {
            await ExportAsync(cancellationToken);
        }
    }

    private async Task<PushPayload?> ExportAsync(CancellationToken cancellationToken)
    {
        if (await export(cancellationToken) is not { } config)
        {
            warn("[clustering] unable to export config from database");
            return null;
        }

        var hashes = ConfigHash.Calculate(config);
        var configured = (config[PluginsField] as JsonArray ?? []).Select(static plugin => plugin?[NameField]?.ToString() ?? "").ToHashSet(StringComparer.Ordinal);
        var message = new JsonObject
        {
            [ClusterProtocol.TypeField] = ClusterProtocol.ReconfigureType,
            ["timestamp"] = time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0,
            ["config_table"] = config,
            [ClusterProtocol.ConfigHashField] = hashes.Config,
            ["hashes"] = new JsonObject(hashes.Parts.Select(static part => KeyValuePair.Create(part.Key, (JsonNode?)JsonValue.Create(part.Value)))),
        };
        var payload = new PushPayload(ClusterProtocol.Encode(message), hashes.Config, configured);
        Volatile.Write(ref _payload, payload);
        return payload;
    }

    private static Dictionary<string, string> PluginMap(JsonArray plugins) =>
        plugins.OfType<JsonObject>()
            .Where(static plugin => plugin[NameField] is not null)
            .GroupBy(static plugin => plugin[NameField]!.ToString(), StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.First()[VersionField]?.ToString() ?? "", StringComparer.Ordinal);
}
