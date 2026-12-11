using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesProtocolRulesTests
{
    private const string GrpcMethodsError = "cannot set 'methods' when 'protocols' is 'grpc' or 'grpcs'";

    [Theory(DisplayName = "errors if no L7 matching attribute set")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_no_l7_matching_attribute_set_for_http(RouterFlavor flavor)
    {
        var suffix = RoutesFixture.ExpressionSuffix(flavor);
        AssertEntityError(flavor, "http", "must set one of 'methods', 'hosts', 'headers', 'paths'" + suffix + " when 'protocols' is 'http'");
        AssertEntityError(flavor, "https", "must set one of 'methods', 'hosts', 'headers', 'paths', 'snis'" + suffix + " when 'protocols' is 'https'");
    }

    [Theory(DisplayName = "errors if no L7 matching attribute set (grpc)")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_no_l7_matching_attribute_set_for_grpc(RouterFlavor flavor)
    {
        var suffix = RoutesFixture.ExpressionSuffix(flavor);
        AssertEntityError(flavor, "grpc", "must set one of 'hosts', 'headers', 'paths'" + suffix + " when 'protocols' is 'grpc'");
        AssertEntityError(flavor, "grpcs", "must set one of 'hosts', 'headers', 'paths', 'snis'" + suffix + " when 'protocols' is 'grpcs'");
    }

    [Theory(DisplayName = "errors if methods attribute is set on grpc/grpcs")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_methods_attribute_is_set_on_grpc(RouterFlavor flavor)
    {
        foreach (var protocol in new[] { "grpc", "grpcs" })
        {
            var result = RoutesFixture.InsertAndValidate(flavor, $$"""
                {"methods": "GET", "paths": ["/foo"], "protocols": ["{{protocol}}"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }
                """);
            ErrorAssert.Equal(new JsonObject { ["methods"] = GrpcMethodsError }.ToJsonString(), result);
        }
    }

    [Theory(DisplayName = "errors if strip_path is set on grpc/grpcs")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_strip_path_is_set_on_grpc(RouterFlavor flavor)
    {
        foreach (var protocol in new[] { "grpc", "grpcs" })
        {
            var result = RoutesFixture.InsertAndValidate(flavor, $$"""
                {"hosts": ["foo.grpc.test"], "protocols": ["{{protocol}}"], "strip_path": true, "service": {"id": "{{RoutesFixture.ServiceId}}"} }
                """);
            ErrorAssert.Equal("""{"strip_path": "cannot set 'strip_path' when 'protocols' is 'grpc' or 'grpcs'"}""", result);
        }
    }

    [Theory(DisplayName = "errors if tls and tls_passthrough set on a same route")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_tls_and_tls_passthrough_set_on_a_same_route(RouterFlavor flavor) =>
        ErrorAssert.Equal(
            """{"protocols": "these sets are mutually exclusive: ('tcp', 'tls', 'udp'), ('tls_passthrough')"}""",
            RoutesFixture.InsertAndValidate(flavor, $$"""
                {"snis": ["foo.grpc.test"], "protocols": ["tls", "tls_passthrough"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }
                """));

    [Theory(DisplayName = "errors if snis is not set on tls_passthrough")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_if_snis_is_not_set_on_tls_passthrough(RouterFlavor flavor) =>
        ErrorAssert.Equal(
            """{"@entity": ["must set snis when 'protocols' is 'tls_passthrough'"]}""",
            RoutesFixture.InsertAndValidate(flavor, $$"""
                {"sources": [{"ip": "127.0.0.1"}], "protocols": ["tls_passthrough"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }
                """));

    private static void AssertEntityError(RouterFlavor flavor, string protocol, string message)
    {
        var result = RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": ["{{protocol}}"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }""");
        ErrorAssert.Equal(new JsonObject { ["@entity"] = new JsonArray(message) }.ToJsonString(), result);
    }
}
