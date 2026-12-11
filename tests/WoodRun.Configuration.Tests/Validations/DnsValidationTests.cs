using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Validations;

public sealed class DnsValidationTests
{
    [Theory]
    [InlineData("dns_resolver")]
    [InlineData("resolver_address")]
    public void Load_RejectsServersThatAreNotAnIpList(string property)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = "1.2.3.4:53;4.3.2.1" });

        Assert.Equal(property + " must be a comma separated list in the form of IPv4/6 or IPv4/6:port, got '1.2.3.4:53;4.3.2.1'", result.Error);
        Assert.Null(result.Configuration);
    }

    [Theory]
    [InlineData("dns_resolver", "198.51.100.0:53")]
    [InlineData("dns_resolver", "[::1]:53")]
    [InlineData("dns_resolver", "198.51.100.0,1.2.3.4:53,::1,[::1]:53")]
    [InlineData("resolver_address", "198.51.100.0:53")]
    [InlineData("resolver_address", "[::1]:53")]
    [InlineData("resolver_address", "198.51.100.0,1.2.3.4:53,::1,[::1]:53")]
    public void Load_AcceptsIpServerLists(string property, string servers)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = servers });

        Assert.Null(result.Error);
        Assert.NotNull(result.Configuration);
    }

    [Theory]
    [InlineData("dns_hostsfile")]
    [InlineData("resolver_hosts_file")]
    public void Load_RejectsAMissingHostsFile(string property)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = "/a_file_that_does_not_exist" });

        Assert.Equal(property + ": file does not exist", result.Error);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_AcceptsAnExistingHostsFile()
    {
        var fileSystem = TestConfiguration.CreateFileSystem().AddFile("/tmp/hosts_file");

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["dns_hostsfile"] = "/tmp/hosts_file" }, fileSystem: fileSystem);

        Assert.Equal("/tmp/hosts_file", configuration.Dns.HostsFile);
    }

    [Fact]
    public void Load_AcceptsAnExistingHostsFileForTheNewClient()
    {
        var fileSystem = TestConfiguration.CreateFileSystem().AddFile("/tmp/hosts_file");

        var configuration = TestConfiguration.LoadValid(overrides: new() { ["resolver_hosts_file"] = "/tmp/hosts_file" }, fileSystem: fileSystem);

        Assert.Equal("/tmp/hosts_file", configuration.Dns.ResolverHostsFile);
    }

    [Fact]
    public void Load_RejectsBadEntriesInTheOrderList()
    {
        var result = TestConfiguration.Load(overrides: new() { ["dns_order"] = "A,CXAME,SRV" });

        Assert.Null(result.Configuration);
        Assert.Equal("dns_order: invalid entry 'CXAME'", result.Error);
    }

    [Fact]
    public void Load_RejectsBadEntriesInTheFamilyList()
    {
        var result = TestConfiguration.Load(overrides: new() { ["resolver_family"] = "A,AAAX,SRV" });

        Assert.Null(result.Configuration);
        Assert.Equal("resolver_family: invalid entry 'AAAX'", result.Error);
    }
}
