using System.Net;
using WoodRun.Balancer.Dns;

namespace WoodRun.Balancer.Tests.Dns;

public sealed class DnsClientTests
{
    [Fact]
    public async Task Resolves_a_records_and_rotates_between_them()
    {
        await using var server = new FakeDnsServer();
        server.Add(A("api.test", "10.0.0.1"));
        server.Add(A("api.test", "10.0.0.2"));
        var client = Client(server, new ManualTime());

        var first = await client.ToIpAsync("api.test", 80, TestContext.Current.CancellationToken);
        var second = await client.ToIpAsync("api.test", 80, TestContext.Current.CancellationToken);

        Assert.Equal(["10.0.0.1", "10.0.0.2"], new[] { first.Address!.ToString(), second.Address!.ToString() }.Order());
        Assert.Equal(80, first.Port);
    }

    [Fact]
    public async Task Srv_records_provide_target_and_port()
    {
        await using var server = new FakeDnsServer();
        server.Add(new DnsRecord { Name = "svc.test", Type = DnsRecordType.Srv, Ttl = 30, Target = "node.test", Port = 8443, Weight = 10, Priority = 1 });
        server.Add(A("node.test", "10.0.0.9"));
        var client = Client(server, new ManualTime());

        var resolved = await client.ToIpAsync("svc.test", 80, TestContext.Current.CancellationToken);

        Assert.Equal(IPAddress.Parse("10.0.0.9"), resolved.Address);
        Assert.Equal(8443, resolved.Port);
    }

    [Fact]
    public async Task Cname_records_are_followed()
    {
        await using var server = new FakeDnsServer();
        server.Add(new DnsRecord { Name = "alias.test", Type = DnsRecordType.Cname, Ttl = 30, Target = "real.test" });
        server.Add(A("real.test", "10.0.0.3"));
        var client = Client(server, new ManualTime());

        var resolved = await client.ToIpAsync("alias.test", 80, TestContext.Current.CancellationToken);

        Assert.Equal(IPAddress.Parse("10.0.0.3"), resolved.Address);
    }

    [Fact]
    public async Task Unknown_names_report_a_name_error_and_are_cached()
    {
        await using var server = new FakeDnsServer();
        var client = Client(server, new ManualTime());

        var first = await client.ToIpAsync("missing.test", 80, TestContext.Current.CancellationToken);
        var queries = server.Queries.Values.Sum();
        await client.ToIpAsync("missing.test", 80, TestContext.Current.CancellationToken);

        Assert.Null(first.Address);
        Assert.Equal("dns server error: 3 name error", first.Error);
        Assert.Equal(queries, server.Queries.Values.Sum());
    }

    [Fact]
    public async Task Records_are_refreshed_after_their_ttl()
    {
        await using var server = new FakeDnsServer();
        server.Add(A("api.test", "10.0.0.1", ttl: 10));
        var time = new ManualTime();
        var client = Client(server, time);
        await client.ResolveAsync("api.test", DnsRecordType.A, TestContext.Current.CancellationToken);
        server.Records[("api.test", DnsRecordType.A)] = [A("api.test", "10.0.0.7", ttl: 10)];

        var cached = await client.ResolveAsync("api.test", DnsRecordType.A, TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromSeconds(11));
        var stale = await client.ResolveAsync("api.test", DnsRecordType.A, TestContext.Current.CancellationToken);
        await Task.Delay(200, TestContext.Current.CancellationToken);
        var refreshed = await client.ResolveAsync("api.test", DnsRecordType.A, TestContext.Current.CancellationToken);

        Assert.Equal("10.0.0.1", cached.Records[0].Address);
        Assert.Equal("10.0.0.1", stale.Records[0].Address);
        Assert.Equal("10.0.0.7", refreshed.Records[0].Address);
    }

    [Fact]
    public async Task Search_domains_and_hosts_are_used()
    {
        await using var server = new FakeDnsServer();
        server.Add(A("db.internal.test", "10.0.0.5"));
        var settings = Settings(server) with
        {
            Search = ["internal.test"],
            Hosts = HostsFile.Parse("127.0.0.1 localhost\n10.9.9.9 pinned.test # comment\n"),
        };
        var client = new DnsClient(settings, new ManualTime());

        var searched = await client.ToIpAsync("db", 80, TestContext.Current.CancellationToken);
        var pinned = await client.ToIpAsync("pinned.test", 80, TestContext.Current.CancellationToken);

        Assert.Equal(IPAddress.Parse("10.0.0.5"), searched.Address);
        Assert.Equal(IPAddress.Parse("10.9.9.9"), pinned.Address);
    }

    [Fact]
    public void Resolv_conf_sets_nameservers_search_and_options()
    {
        var settings = ResolvConf.Apply(new DnsClientSettings(), "nameserver 10.1.1.1\nsearch a.test b.test\noptions ndots:3 timeout:4 attempts:2\n");

        Assert.Equal(new IPEndPoint(IPAddress.Parse("10.1.1.1"), 53), settings.Nameservers.Single());
        Assert.Equal(["a.test", "b.test"], settings.Search);
        Assert.Equal(3, settings.Ndots);
        Assert.Equal(TimeSpan.FromSeconds(4), settings.Timeout);
        Assert.Equal(2, settings.Attempts);
    }

    private static DnsClient Client(FakeDnsServer server, TimeProvider time) => new(Settings(server), time);

    private static DnsClientSettings Settings(FakeDnsServer server) => new() { Nameservers = [server.Endpoint], Timeout = TimeSpan.FromSeconds(1), Attempts = 1 };

    private static DnsRecord A(string name, string address, int ttl = 30) =>
        new() { Name = name, Type = DnsRecordType.A, Ttl = ttl, Address = address };
}
