using System.Net.WebSockets;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

public sealed class DataPlane(DataPlaneOptions options, Func<ConfigUpdate, CancellationToken, Task<string?>> apply, Func<string> currentHash, TimeProvider time, Action<string> warn) : IAsyncDisposable
{
    private const int MinimumReconnectSeconds = 5;
    private const int MaximumReconnectSeconds = 10;

    private readonly CancellationTokenSource _stopping = new();
    private Task _loop = Task.CompletedTask;

    public bool Connected { get; private set; }

    public void Start() => _loop = RunAsync(_stopping.Token);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stopping.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await ConnectAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is WebSocketException or IOException or System.Net.Http.HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                warn($"[clustering] connection to control plane {options.ControlPlane} broken: {exception.Message}");
            }

            Connected = false;
            var delay = TimeSpan.FromSeconds(Random.Shared.Next(MinimumReconnectSeconds, MaximumReconnectSeconds + 1));
            await Task.Delay(delay, time, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task ConnectAsync(CancellationToken cancellationToken)
    {
        var client = new ClientWebSocket();
        client.Options.ClientCertificates = [options.Tls.Certificate];
        client.Options.RemoteCertificateValidationCallback = options.Tls.ControlPlaneValidator(Host(options.ControlPlane));
        await client.ConnectAsync(Address(), cancellationToken);
        using var socket = new MessageSocket(client, options.MaxPayload);
        await socket.SendAsync(BasicInfo(), cancellationToken);
        Connected = true;
        using var session = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pinger = PingAsync(socket, session.Token);
        try
        {
            await ReadAsync(socket, session.Token);
        }
        finally
        {
            await session.CancelAsync();
            await pinger.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            await socket.CloseAsync();
        }
    }

    private async Task ReadAsync(MessageSocket socket, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var message = await socket.ReceiveAsync(ClusterProtocol.PingWait, cancellationToken);
            if (message is null)
            {
                return;
            }

            if (ClusterProtocol.TypeOf(message) == ClusterProtocol.ReconfigureType && Update(message) is { } update && update.Hash != currentHash())
            {
                if (await apply(update, cancellationToken) is { } error)
                {
                    warn($"[clustering] unable to update running config: {error}");
                }

                await SendPingAsync(socket, cancellationToken);
            }
        }
    }

    private async Task PingAsync(MessageSocket socket, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await SendPingAsync(socket, cancellationToken);
            await Task.Delay(ClusterProtocol.PingInterval, time, cancellationToken);
        }
    }

    private Task SendPingAsync(MessageSocket socket, CancellationToken cancellationToken) =>
        socket.SendAsync(new JsonObject { [ClusterProtocol.TypeField] = ClusterProtocol.PingType, [ClusterProtocol.ConfigHashField] = currentHash() }, cancellationToken);

    private JsonObject BasicInfo() => new()
    {
        [ClusterProtocol.TypeField] = ClusterProtocol.BasicInfoType,
        ["plugins"] = new JsonArray([.. options.Plugins.Select(static plugin => (JsonNode?)new JsonObject { ["name"] = plugin.Key, ["version"] = plugin.Value })]),
        ["labels"] = options.Labels?.DeepClone(),
    };

    private Uri Address() =>
        new($"wss://{options.ControlPlane}{ClusterProtocol.Path}?{ClusterProtocol.NodeIdArgument}={Uri.EscapeDataString(options.NodeId)}&{ClusterProtocol.NodeHostnameArgument}={Uri.EscapeDataString(options.Hostname)}&{ClusterProtocol.NodeVersionArgument}={Uri.EscapeDataString(options.Version)}");

    private static ConfigUpdate? Update(JsonObject message)
    {
        if (message["config_table"] is not JsonObject config || message[ClusterProtocol.ConfigHashField]?.ToString() is not { Length: > 0 } hash)
        {
            return null;
        }

        var hashes = (message["hashes"] as JsonObject ?? []).ToDictionary(static entry => entry.Key, static entry => entry.Value?.ToString() ?? "", StringComparer.Ordinal);
        return new ConfigUpdate(config, hash, hashes);
    }

    private static string Host(string address)
    {
        var separator = address.LastIndexOf(':');
        return (separator > 0 ? address[..separator] : address).Trim('[', ']');
    }
}
