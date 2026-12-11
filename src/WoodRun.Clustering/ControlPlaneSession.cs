using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

internal sealed class ControlPlaneSession(MessageSocket socket, DataPlaneRecord record, IReadOnlyDictionary<string, string> plugins, ControlPlaneOptions options, IDataPlaneRegistry registry, TimeProvider time)
{
    private DataPlaneRecord _record = record;

    public async Task RunAsync(Func<PushPayload?> current, CancellationToken cancellationToken)
    {
        if (current() is { } payload)
        {
            await SendAsync(payload, cancellationToken);
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            var message = await socket.ReceiveAsync(ClusterProtocol.PingWait, cancellationToken);
            if (message is null || ClusterProtocol.TypeOf(message) != ClusterProtocol.PingType)
            {
                return;
            }

            var hash = message[ClusterProtocol.ConfigHashField] is JsonValue value && value.TryGetValue<string>(out var text) ? text : Hashing.ConfigHash.Empty;
            await RecordAsync(_record with { ConfigHash = hash.Length == 0 ? Hashing.ConfigHash.Empty : hash, LastSeen = time.GetUtcNow().ToUnixTimeSeconds() }, cancellationToken);
            await socket.SendAsync(new JsonObject { [ClusterProtocol.TypeField] = ClusterProtocol.PongType }, cancellationToken);
        }
    }

    public async Task SendAsync(PushPayload payload, CancellationToken cancellationToken)
    {
        var (error, status) = VersionCompatibility.CheckConfiguration(options.Plugins, payload.ConfiguredPlugins, plugins);
        if (status != _record.SyncStatus)
        {
            await RecordAsync(_record with { SyncStatus = status }, cancellationToken);
        }

        if (error is null)
        {
            await socket.SendAsync(payload.Message, cancellationToken);
        }
    }

    private async Task RecordAsync(DataPlaneRecord next, CancellationToken cancellationToken)
    {
        _record = next;
        await registry.RecordAsync(next, cancellationToken);
    }
}
