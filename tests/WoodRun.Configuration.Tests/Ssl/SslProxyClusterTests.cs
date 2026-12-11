using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslProxyClusterTests
{
    [Fact]
    public void Load_RequiresClusterCertificateAndKeyFilesToExist()
    {
        var result = TestConfiguration.Load(overrides: DataPlane("path/woodrun_clustering.crt", "path/woodrun_clustering.key"));

        Assert.Equal(2, result.Errors.Length);
        Assert.Contains("cluster_cert: failed loading certificate from path/woodrun_clustering.crt", result.Errors);
        Assert.Contains("cluster_cert_key: failed loading key from path/woodrun_clustering.key", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_RequiresTheClusterCaCertificateFileToExist()
    {
        var overrides = DataPlane(TestConfiguration.ClusteringCertificate, TestConfiguration.ClusteringKey);
        overrides["cluster_ca_cert"] = "path/woodrun_clustering_ca.crt";

        var result = TestConfiguration.Load(overrides: overrides);

        Assert.Single(result.Errors);
        Assert.Contains("cluster_ca_cert: failed loading certificate from path/woodrun_clustering_ca.crt", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_TrustsTheClusterCertificateOnDataPlanes()
    {
        var configuration = TestConfiguration.LoadValid(overrides: DataPlane(TestConfiguration.ClusteringCertificate, TestConfiguration.ClusteringKey));
        Assert.Contains(TestConfiguration.Absolute(TestConfiguration.ClusteringCertificate), configuration.Tls.TrustedCertificates);
        Assert.Contains(".ca_combined", configuration.Tls.TrustedCertificatesCombined, StringComparison.Ordinal);

        var overrides = DataPlane(TestConfiguration.ClusteringCertificate, TestConfiguration.ClusteringKey);
        overrides["cluster_mtls"] = "pki";
        overrides["cluster_ca_cert"] = TestConfiguration.ClusteringCaCertificate;
        configuration = TestConfiguration.LoadValid(overrides: overrides);
        Assert.Contains(TestConfiguration.Absolute(TestConfiguration.ClusteringCaCertificate), configuration.Tls.TrustedCertificates);
    }

    [Fact]
    public void Load_TrustsBase64ClusterCertificatesOnDataPlanes()
    {
        var certificate = TestConfiguration.Pem("cert.pem");
        var caCertificate = TestConfiguration.Pem("cert_ca.pem");
        var key = TestConfiguration.Pem("key.pem");

        var configuration = TestConfiguration.LoadValid(overrides: DataPlane(TestConfiguration.Base64(certificate), TestConfiguration.Base64(key)));
        Assert.Contains(certificate, configuration.Tls.TrustedCertificates);

        var overrides = DataPlane(TestConfiguration.Base64(certificate), TestConfiguration.Base64(key));
        overrides["cluster_mtls"] = "pki";
        overrides["cluster_ca_cert"] = TestConfiguration.Base64(caCertificate);
        configuration = TestConfiguration.LoadValid(overrides: overrides);
        Assert.Contains(caCertificate, configuration.Tls.TrustedCertificates);
    }

    [Theory]
    [InlineData("http://cool:pwd@localhost:2333")]
    [InlineData("http://😉.tld")]
    [InlineData("http://%F0%9F%98%89.tld")]
    [InlineData("http://user:password%23@localhost:2333")]
    public void Load_AcceptsAValidProxyServer(string proxyServer)
    {
        var result = TestConfiguration.Load(overrides: new() { ["proxy_server"] = proxyServer });

        Assert.Empty(result.Errors);
        Assert.NotNull(result.Configuration);
    }

    [Theory]
    [InlineData("://localhost:2333", "proxy_server missing scheme")]
    [InlineData("cool://localhost:2333", "proxy_server only supports \"http\" and \"https\", got cool")]
    [InlineData("http://:2333", "proxy_server missing host")]
    [InlineData("http://localhost:2333/?a=1", "fragments, query strings or parameters are meaningless in proxy configuration")]
    [InlineData("http://user:password#@localhost:2333", "fragments, query strings or parameters are meaningless in proxy configuration")]
    public void Load_RejectsAnInvalidProxyServer(string proxyServer, string error)
    {
        var result = TestConfiguration.Load(overrides: new() { ["proxy_server"] = proxyServer });

        Assert.Contains(error, result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_AllowsClusterUseProxyOnDataPlanesOnly()
    {
        var overrides = DataPlane(TestConfiguration.ClusteringCertificate, TestConfiguration.ClusteringKey);
        overrides["cluster_use_proxy"] = "on";
        var result = TestConfiguration.Load(overrides: overrides);
        Assert.Contains("cluster_use_proxy is turned on but no proxy_server is configured", result.Errors);
        Assert.Null(result.Configuration);

        overrides["proxy_server"] = "http://user:pass@localhost:2333/";
        result = TestConfiguration.Load(overrides: overrides);
        Assert.Empty(result.Errors);
        Assert.NotNull(result.Configuration);

        result = TestConfiguration.Load(overrides: new()
        {
            ["role"] = "control_plane",
            ["cluster_cert"] = TestConfiguration.ClusteringCertificate,
            ["cluster_cert_key"] = TestConfiguration.ClusteringKey,
            ["cluster_use_proxy"] = "on",
        });
        Assert.Contains("cluster_use_proxy can not be used when role = \"control_plane\"", result.Errors);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_KeepsConfiguredTrustedCertificates_WhenAddingClusterCertificates()
    {
        var overrides = DataPlane(TestConfiguration.ClusteringCertificate, TestConfiguration.ClusteringKey);
        overrides["lua_ssl_trusted_certificate"] = TestConfiguration.SpecCertificate + "," + TestConfiguration.ClusteringClientCertificate;
        var configuration = TestConfiguration.LoadValid(overrides: overrides);
        Assert.Equal(
            [Absolute(TestConfiguration.SpecCertificate), Absolute(TestConfiguration.ClusteringClientCertificate), Absolute(TestConfiguration.ClusteringCertificate)],
            configuration.Tls.TrustedCertificates);

        overrides["cluster_mtls"] = "pki";
        overrides["cluster_ca_cert"] = TestConfiguration.ClusteringCaCertificate;
        configuration = TestConfiguration.LoadValid(overrides: overrides);
        Assert.Equal(
            [Absolute(TestConfiguration.SpecCertificate), Absolute(TestConfiguration.ClusteringClientCertificate), Absolute(TestConfiguration.ClusteringCaCertificate)],
            configuration.Tls.TrustedCertificates);
        Assert.Contains(".ca_combined", configuration.Tls.TrustedCertificatesCombined, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_DoesNotTrustClusterCertificatesOnControlPlanes()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["role"] = "control_plane",
            ["database"] = "postgres",
            ["cluster_cert"] = TestConfiguration.ClusteringCertificate,
            ["cluster_cert_key"] = TestConfiguration.ClusteringKey,
            ["cluster_ca_cert"] = TestConfiguration.ClusteringCaCertificate,
        });

        Assert.DoesNotContain(Absolute(TestConfiguration.ClusteringCaCertificate), configuration.Tls.TrustedCertificates);
    }

    private static string Absolute(string path) => TestConfiguration.Absolute(path);

    private static Dictionary<string, ConfigurationValue> DataPlane(string certificate, string key) => new()
    {
        ["role"] = "data_plane",
        ["database"] = "off",
        ["cluster_cert"] = certificate,
        ["cluster_cert_key"] = key,
    };
}
