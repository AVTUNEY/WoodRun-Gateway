using System.Net.Http.Json;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeGateway : IAsyncDisposable
{
    private const string ProxyListen = "127.0.0.1:0, 127.0.0.1:0 ssl";

    private readonly string _prefix;

    private AcmeGateway(string prefix, GatewayHost host, AcmeDefinition definition)
    {
        _prefix = prefix;
        Host = host;
        Definition = definition;
        Proxy = new HttpClient { BaseAddress = ProxyHttp };
        Admin = new HttpClient { BaseAddress = host.AdminAddresses[0] };
    }

    public GatewayHost Host { get; }

    public AcmeDefinition Definition { get; }

    public HttpClient Proxy { get; }

    public HttpClient Admin { get; }

    public X509Certificate2Collection TrustedRoots { get; } = [];

    public Uri ProxyHttp => Host.ProxyAddresses.Single(static uri => uri.Scheme == Uri.UriSchemeHttp);

    public int ProxyTlsPort => Host.ProxyAddresses.Single(static uri => uri.Scheme == Uri.UriSchemeHttps).Port;

    public AcmeShmZone Shm => Definition.Runtime.Zone("woodrun");

    public static async Task<AcmeGateway> StartAsync(string declarativeConfig)
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-acme-tests-").FullName;
        var loaded = new WoodRunConfigurationLoader().Load(overrides: new Dictionary<string, ConfigurationValue>
        {
            ["prefix"] = prefix,
            ["database"] = "off",
            ["proxy_listen"] = ProxyListen,
            ["admin_listen"] = "127.0.0.1:0",
            ["status_listen"] = "off",
            ["declarative_config_string"] = declarativeConfig,
            ["stream_listen"] = "off",
        });
        var configuration = loaded.Configuration ?? throw new InvalidOperationException(loaded.Error);
        AcmeDefinition? definition = null;
        var plugins = new GatewayPlugins(services => Plugins(services, created => definition = created));
        var created = GatewayNodeFactory.Create(configuration, plugins);
        var node = created.Node ?? throw new InvalidOperationException(created.Error);
        var host = await GatewayHost.StartAsync(configuration, node, plugins, TestContext.Current.CancellationToken);
        return new AcmeGateway(prefix, host, definition ?? throw new InvalidOperationException("the acme plugin was not created"));
    }

    public async Task<HttpResponseMessage> GetAsync(string path, string host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Host = host;
        return await Proxy.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> ReloadAsync(string declarativeConfig)
    {
        using var content = new StringContent(declarativeConfig, Encoding.UTF8, "application/json");
        return await Admin.PostAsync("/config", content, TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> AdminPostAsync(string path, object body) =>
        Admin.PostAsJsonAsync(path, body, TestContext.Current.CancellationToken);

    public async Task<X509Certificate2> ServerCertificateAsync(string serverName, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", ProxyTlsPort, cancellationToken);
        await using var tls = new SslStream(client.GetStream(), leaveInnerStreamOpen: false, static (_, certificate, _, _) => certificate is not null);
        var policy = new X509ChainPolicy
        {
            TrustMode = X509ChainTrustMode.CustomRootTrust,
            RevocationMode = X509RevocationMode.NoCheck,
            DisableCertificateDownloads = true,
        };
        policy.CustomTrustStore.AddRange(TrustedRoots);
        var options = new SslClientAuthenticationOptions { TargetHost = serverName, AllowTlsResume = false, CertificateChainPolicy = policy };
        await tls.AuthenticateAsClientAsync(options, cancellationToken);
        return X509CertificateLoader.LoadCertificate(tls.RemoteCertificate!.GetRawCertData());
    }

    private static IReadOnlyList<IPluginDefinition> Plugins(PluginServices services, Action<AcmeDefinition> capture)
    {
        var all = BundledPlugins.Create(services);
        if (!ReferenceEquals(services, PluginServices.Default))
        {
            capture(all.OfType<AcmeDefinition>().Single());
        }

        return all;
    }

    public async ValueTask DisposeAsync()
    {
        Proxy.Dispose();
        Admin.Dispose();
        await Host.DisposeAsync();
        Directory.Delete(_prefix, recursive: true);
    }
}
