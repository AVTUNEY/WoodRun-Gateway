using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesStreamContextTests
{
    private static readonly string[] _streamProtocols = ["tcp", "tls", "udp"];

    [Theory(DisplayName = "'protocol' accepts 'tcp'")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Protocol_accepts_tcp(RouterFlavor flavor) => AssertAccepts(flavor, "tcp");

    [Theory(DisplayName = "'protocol' accepts 'tls'")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Protocol_accepts_tls(RouterFlavor flavor) => AssertAccepts(flavor, "tls");

    [Theory(DisplayName = "'protocol' accepts 'udp'")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Protocol_accepts_udp(RouterFlavor flavor) => AssertAccepts(flavor, "udp");

    [Theory(DisplayName = "if 'protocol = tcp/tls/udp', then 'paths' is empty")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void If_protocol_is_stream_then_paths_is_empty(RouterFlavor flavor) =>
        AssertRejected(flavor, "paths", "[\"/\"]");

    [Theory(DisplayName = "if 'protocol = tcp/tls/udp', then 'methods' is empty")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void If_protocol_is_stream_then_methods_is_empty(RouterFlavor flavor) =>
        AssertRejected(flavor, "methods", "[\"GET\"]");

    [Theory(DisplayName = "errors if no L4 matching attribute set")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_no_l4_matching_attribute_set(RouterFlavor flavor)
    {
        foreach (var protocol in _streamProtocols)
        {
            var result = RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": ["{{protocol}}"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }""");
            var message = "must set one of 'sources', 'destinations', 'snis'" + RoutesFixture.ExpressionSuffix(flavor)
                + " when 'protocols' is 'tcp', 'tls' or 'udp'";
            ErrorAssert.Equal(new JsonObject { ["@entity"] = new JsonArray(message) }.ToJsonString(), result);
        }
    }

    private static void AssertAccepts(RouterFlavor flavor, string protocol)
    {
        var routes = RoutesFixture.Routes(flavor);
        var route = EntityTestSchemas.Insert(routes, $$"""
            {"protocols": ["{{protocol}}"], "sources": [{"ip": "127.0.0.1"}], "service": {"id": "{{RoutesFixture.ServiceId}}"} }
            """);

        ErrorAssert.Valid(routes.Validate(route));
        TestJson.Equal($"[\"{protocol}\"]", route["protocols"]);
    }

    private static void AssertRejected(RouterFlavor flavor, string field, string value)
    {
        foreach (var protocol in _streamProtocols)
        {
            var result = RoutesFixture.InsertAndValidate(flavor, $$"""
                {
                  "protocols": ["{{protocol}}"], "sources": [{"ip": "127.0.0.1"}], "{{field}}": {{value}},
                  "service": {"id": "{{RoutesFixture.ServiceId}}"}
                }
                """);
            var message = "cannot set '" + field + "' when 'protocols' is 'tcp', 'tls', 'tls_passthrough' or 'udp'";
            ErrorAssert.Equal(new JsonObject { [field] = message }.ToJsonString(), result);
        }
    }
}
