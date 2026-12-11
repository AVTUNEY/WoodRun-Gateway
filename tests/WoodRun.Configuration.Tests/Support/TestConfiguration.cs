using WoodRun.Configuration.Files;

namespace WoodRun.Configuration.Tests.Support;

internal static class TestConfiguration
{
    public const string TestConfPath = "spec/woodrun_tests.conf";
    public const string ToStripPath = "spec/fixtures/to-strip.conf";
    public const string NginxDirectivesPath = "spec/fixtures/nginx-directives.conf";
    public const string InvalidPath = "spec/fixtures/invalid.conf";
    public const string SpecCertificate = "spec/fixtures/woodrun_spec.crt";
    public const string SpecKey = "spec/fixtures/woodrun_spec.key";
    public const string ClusteringCertificate = "spec/fixtures/woodrun_clustering.crt";
    public const string ClusteringKey = "spec/fixtures/woodrun_clustering.key";
    public const string ClusteringCaCertificate = "spec/fixtures/woodrun_clustering_ca.crt";
    public const string ClusteringClientCertificate = "spec/fixtures/woodrun_clustering_client.crt";
    public const string HostsFile = "spec/fixtures/hosts";
    public const string SystemHostsFile = "/etc/hosts";

    public static FakeFileSystem CreateFileSystem() =>
        new FakeFileSystem()
            .AddFile(SystemHostsFile)
            .AddFile(HostsFile)
            .AddFile(SpecCertificate)
            .AddFile(SpecKey)
            .AddFile(ClusteringCertificate)
            .AddFile(ClusteringKey)
            .AddFile(ClusteringCaCertificate)
            .AddFile(ClusteringClientCertificate)
            .AddFile(TestConfPath, Fixture("woodrun_tests.conf"))
            .AddFile(ToStripPath, Fixture("to-strip.conf"))
            .AddFile(NginxDirectivesPath, Fixture("nginx-directives.conf"))
            .AddFile(InvalidPath, Fixture("invalid.conf"));

    public static ConfigurationLoadResult Load(
        string? path = null,
        Dictionary<string, ConfigurationValue>? overrides = null,
        FakeEnvironment? environment = null,
        FakeFileSystem? fileSystem = null)
    {
        var loader = new WoodRunConfigurationLoader(environment ?? new FakeEnvironment(), fileSystem ?? CreateFileSystem());
        return loader.Load(path, overrides);
    }

    public static WoodRunConfiguration LoadValid(
        string? path = null,
        Dictionary<string, ConfigurationValue>? overrides = null,
        FakeEnvironment? environment = null,
        FakeFileSystem? fileSystem = null)
    {
        var result = Load(path, overrides, environment, fileSystem);
        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.Errors));
        return result.Configuration;
    }

    public static string Absolute(string path) => PathNormalizer.Absolute(FakeFileSystem.WorkingDirectory, path);

    public static string Pem(string name) => Fixture(Path.Combine("ssl", name));

    public static string Base64(string text) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text));

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
