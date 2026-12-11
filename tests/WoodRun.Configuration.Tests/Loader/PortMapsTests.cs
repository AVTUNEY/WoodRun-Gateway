using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class PortMapsTests
{
    [Fact]
    public void Load_PortMapsAndHostPortsAreEmpty_WhenNotSpecified()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath, []);

        Assert.Empty(configuration.Proxy.PortMaps);
        Assert.Empty(configuration.Proxy.HostPorts);
    }

    [Fact]
    public void Load_PortMapsAndHostPortsAreFilled_WhenSpecified()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath, new() { ["port_maps"] = "80:8000,443:8443" });

        Assert.Equal(["80:8000", "443:8443"], configuration.Proxy.PortMaps);
        Assert.Equal(80, configuration.Proxy.HostPorts[8000]);
        Assert.Equal(443, configuration.Proxy.HostPorts[8443]);
        Assert.Equal(2, configuration.Proxy.HostPorts.Count);
    }

    [Fact]
    public void Load_RejectsAnInvalidPortMap()
    {
        var result = TestConfiguration.Load(TestConfiguration.TestConfPath, new() { ["port_maps"] = "src:dst" });

        Assert.Equal("invalid port mapping (`port_maps`): src:dst", result.Error);
    }

    [Fact]
    public void Load_ExplainsThatCassandraIsNotSupported()
    {
        var result = TestConfiguration.Load(overrides: new() { ["database"] = "cassandra" });

        Assert.Equal("Cassandra as a datastore for WoodRun is not supported in versions 3.4 and above. Please use Postgres.", result.Error);
    }
}
