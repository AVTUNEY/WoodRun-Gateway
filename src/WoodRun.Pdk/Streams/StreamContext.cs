using System.Net;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Streams;

public sealed class StreamContext(ConfigSnapshot snapshot, IPEndPoint? client, int serverPort, string protocol)
{
    public const int SuccessStatus = 200;

    private Dictionary<string, object?>? _shared;
    private List<Logging.SerializeValue>? _serializeEdits;

    public ConfigSnapshot Snapshot { get; } = snapshot;

    public IPEndPoint? Client { get; } = client;

    public IPAddress? ClientIp => Client?.Address;

    public int ServerPort { get; } = serverPort;

    public string Protocol { get; internal set; } = protocol;

    public string? Sni { get; internal set; }

    public Route? Route { get; internal set; }

    public Service? Service { get; internal set; }

    public Consumer? Consumer { get; internal set; }

    public Credential? Credential { get; internal set; }

    public int Status { get; internal set; } = SuccessStatus;

    public bool Exited { get; private set; }

    public StreamLog Log { get; } = new();

    public IDictionary<string, object?> Shared => _shared ??= new(StringComparer.Ordinal);

    public IReadOnlyList<Logging.SerializeValue> SerializeEdits => _serializeEdits ?? [];

    internal void TlsNegotiated(string version, string cipher)
    {
        Log.TlsVersion = version;
        Log.TlsCipher = cipher;
    }

    public void Exit(int status)
    {
        Status = status;
        Exited = true;
    }

    public void SetSerializeValue(string key, System.Text.Json.Nodes.JsonNode? value, Logging.SerializeMode mode = Logging.SerializeMode.Set) =>
        (_serializeEdits ??= []).Add(new Logging.SerializeValue(key, value, mode));
}
