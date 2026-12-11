using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeRuntime(PluginServices services)
{
    private const string LogCategory = "woodrun.acme";

    private readonly ConcurrentDictionary<string, AcmeShmZone> _zones = new(StringComparer.Ordinal);
    private readonly Lazy<HttpMessageInvoker> _unverified = new(static () => Invoker(verify: false));

    private ConfigSnapshot _snapshot = ConfigSnapshot.Empty;
    private AcmeConfig? _current;

    public PluginServices Services { get; } = services;

    public ILogger Logger { get; } = services.LoggerFactory.CreateLogger(LogCategory);

    public AcmeCache Cache { get; } = new(services.TimeProvider);

    public TimeProvider Time => Services.TimeProvider;

    public bool IsDbless => Services.Storage is null;

    public bool IsHybridMode => Services.IsHybridMode;

    public bool IsDataPlane => Services.Role == PluginServices.DataPlaneRole;

    public ConfigSnapshot Snapshot
    {
        get => Volatile.Read(ref _snapshot);
        set => Volatile.Write(ref _snapshot, value);
    }

    public AcmeConfig? Current
    {
        get => Volatile.Read(ref _current);
        set => Volatile.Write(ref _current, value);
    }

    public long Now => Time.GetUtcNow().ToUnixTimeSeconds();

    public AcmeContext Context(ConfigSnapshot? snapshot = null) => new(this, snapshot ?? Snapshot);

    public AcmeShmZone Zone(string name) => _zones.GetOrAdd(name, _ => new AcmeShmZone(Time));

    public HttpMessageInvoker Http(bool verify) => verify ? Services.HttpClient : _unverified.Value;

    private static HttpMessageInvoker Invoker(bool verify) => new(new SocketsHttpHandler
    {
        SslOptions = { RemoteCertificateValidationCallback = (_, _, _, errors) => !verify || errors == System.Net.Security.SslPolicyErrors.None },
    });
}
