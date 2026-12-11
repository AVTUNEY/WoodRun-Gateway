using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesSourcesAndDestinationsTests
{
    private static readonly string[] _streamProtocols = ["tcp", "tls", "udp"];

    public static TheoryData<RouterFlavor, string> Cases { get; } = Combine();

    [Theory(DisplayName = "'<sources|destinations>' accepts valid IPs and ports")]
    [MemberData(nameof(Cases))]
    public void Accepts_valid_ips_and_ports(RouterFlavor flavor, string field) =>
        AssertFirstEndpoint(flavor, field, """[{"ip": "127.75.78.72", "port": 8000}]""", """{"ip": "127.75.78.72", "port": 8000}""");

    [Theory(DisplayName = "'<sources|destinations>' accepts valid IPs (no port)")]
    [MemberData(nameof(Cases))]
    public void Accepts_valid_ips_without_port(RouterFlavor flavor, string field) =>
        AssertFirstEndpoint(flavor, field, """[{"ip": "127.0.0.1"}, {"ip": "127.75.78.72", "port": 8000}]""", """{"ip": "127.0.0.1", "port": null}""");

    [Theory(DisplayName = "'<sources|destinations>' accepts valid ports (no IP)")]
    [MemberData(nameof(Cases))]
    public void Accepts_valid_ports_without_ip(RouterFlavor flavor, string field) =>
        AssertFirstEndpoint(flavor, field, """[{"port": 8000}, {"ip": "127.75.78.72", "port": 8000}]""", """{"ip": null, "port": 8000}""");

    [Theory(DisplayName = "'<sources|destinations>' rejects invalid 'port' values")]
    [MemberData(nameof(Cases))]
    public void Rejects_invalid_port_values(RouterFlavor flavor, string field)
    {
        foreach (var protocol in _streamProtocols)
        {
            var result = Validate(flavor, field, protocol, """[{"ip": "127.0.0.1"}, {"ip": "127.75.78.72", "port": 65536}]""");
            ErrorAssert.Equal($$"""{"{{field}}": [null, {"port": "value should be between 0 and 65535"}]}""", result);
        }
    }

    [Theory(DisplayName = "'<sources|destinations>' rejects invalid 'ip' values")]
    [MemberData(nameof(Cases))]
    public void Rejects_invalid_ip_values(RouterFlavor flavor, string field) =>
        AssertRejectedIps(flavor, field, ["127.", ":::1", "-1", "localhost", "foo", "f", "example.org"]);

    [Theory(DisplayName = "'<sources|destinations>' accepts valid 'ip cidr' values")]
    [MemberData(nameof(Cases))]
    public void Accepts_valid_ip_cidr_values(RouterFlavor flavor, string field)
    {
        foreach (var ip in new[] { "0.0.0.0/0", "::/0", "0.0.0.0/1", "::/1", "0.0.0.0/32", "::/128" })
        {
            foreach (var protocol in _streamProtocols)
            {
                ErrorAssert.Valid(Validate(flavor, field, protocol, Endpoints(ip)));
            }
        }
    }

    [Theory(DisplayName = "'<sources|destinations>' rejects invalid 'ip cidr' values")]
    [MemberData(nameof(Cases))]
    public void Rejects_invalid_ip_cidr_values(RouterFlavor flavor, string field) =>
        AssertRejectedIps(flavor, field, ["1/0", "2130706433/2", "4294967295/3", "-1/0", "4294967296/2", "0.0.0.0/a", "::/a", "0.0.0.0/-1", "::/-1", "0.0.0.0/33", "::/129"]);

    private static void AssertRejectedIps(RouterFlavor flavor, string field, IEnumerable<string> ips)
    {
        foreach (var ip in ips)
        {
            foreach (var protocol in _streamProtocols)
            {
                var result = Validate(flavor, field, protocol, Endpoints(ip));
                Assert.Equal("invalid ip or cidr range: '" + ip + "'", EntityTestSchemas.Message(result, field, 1, "ip"));
            }
        }
    }

    private static void AssertFirstEndpoint(RouterFlavor flavor, string field, string endpoints, string expected)
    {
        foreach (var protocol in _streamProtocols)
        {
            var routes = RoutesFixture.Routes(flavor);
            var route = EntityTestSchemas.Insert(routes, Route(field, protocol, endpoints));
            ErrorAssert.Valid(routes.Validate(route));
            TestJson.Equal($"[\"{protocol}\"]", route["protocols"]);
            TestJson.Equal(expected, route[field]![0]);
        }
    }

    private static ValidationResult Validate(RouterFlavor flavor, string field, string protocol, string endpoints) =>
        RoutesFixture.InsertAndValidate(flavor, Route(field, protocol, endpoints));

    private static string Route(string field, string protocol, string endpoints) =>
        $$"""{"protocols": ["{{protocol}}"], "{{field}}": {{endpoints}}, "service": {"id": "{{RoutesFixture.ServiceId}}"} }""";

    private static string Endpoints(string ip) => $$"""[{"ip": "{{ip}}"}, {"ip": "127.75.78.72", "port": 8000}]""";

    private static TheoryData<RouterFlavor, string> Combine()
    {
        var data = new TheoryData<RouterFlavor, string>();
        foreach (var flavor in new[] { RouterFlavor.Traditional, RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions })
        {
            data.Add(flavor, "sources");
            data.Add(flavor, "destinations");
        }

        return data;
    }
}
