using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesExpressionValidationTests
{
    private const RouterFlavor Flavor = RouterFlavor.Expressions;

    [Fact(DisplayName = "validates a 'not' expression")]
    public void Validates_a_not_expression() => AssertValid("http",
        "!(http.method == \"GET\") && !(http.host == \"example.com\") && !(http.path ^= \"/foo\")");

    [Fact(DisplayName = "validates a valid http route")]
    public void Validates_a_valid_http_route() =>
        AssertValid("http", "http.method == \"GET\" && http.host == \"example.com\" && http.path == \"/ovo\"");

    [Fact(DisplayName = "validates a valid stream route")]
    public void Validates_a_valid_stream_route() => AssertValid("tcp", "net.src.ip == 1.2.3.4 && net.src.port == 80");

    [Fact(DisplayName = "fails when path is invalid")]
    public void Fails_when_path_is_invalid() =>
        AssertInvalid("http", "http.method == \"GET\" && http.path ~ \"/[abc/*/user$\"");

    [Fact(DisplayName = "fails when ip address is invalid")]
    public void Fails_when_ip_address_is_invalid() => AssertInvalid("tcp", "net.src.ip in 1.2.3.4/16 && net.src.port == 80");

    [Fact(DisplayName = "fails if http route's field appears in stream route")]
    public void Fails_if_http_routes_field_appears_in_stream_route() =>
        AssertInvalid("tcp", "http.method == \"GET\" && net.src.ip == 1.2.3.4 && net.src.port == 80");

    [Fact(DisplayName = "http route still supports net.port but with warning")]
    public void Http_route_still_supports_net_port_but_with_warning() =>
        AssertValid("grpc", "http.method == \"GET\" && net.port == 8000");

    [Fact(DisplayName = "http route supports net.src.* fields")]
    public void Http_route_supports_net_src_fields() =>
        AssertValid("https", "http.method == \"GET\" && net.src.ip == 1.2.3.4 && net.src.port == 80");

    [Fact(DisplayName = "http route supports net.dst.* fields")]
    public void Http_route_supports_net_dst_fields() =>
        AssertValid("grpcs", "http.method == \"GET\" && net.dst.ip == 1.2.3.4 && net.dst.port == 80");

    [Fact(DisplayName = "http route supports http.path.segments.* fields")]
    public void Http_route_supports_http_path_segments_fields()
    {
        string[] expressions =
        [
            "http.path.segments.0 == \"foo\"",
            "http.path.segments.1 ^= \"bar\"",
            "http.path.segments.20_30 ~ r#\"x/y\"#",
            "http.path.segments.len == 10",
        ];
        foreach (var expression in expressions)
        {
            AssertValid("grpcs", expression);
        }
    }

    [Fact(DisplayName = "fails if http route has invalid http.path.segments.* fields")]
    public void Fails_if_http_route_has_invalid_http_path_segments_fields()
    {
        foreach (var expression in RouteSegmentFieldsTests.WrongExpressions)
        {
            AssertInvalid("http", expression);
        }
    }

    private static ValidationResult Validate(string protocol, string expression) => RoutesFixture.InsertAndValidate(Flavor, new JsonObject
    {
        ["id"] = RoutesFixture.AValidUuid,
        ["name"] = "my_route",
        ["protocols"] = new JsonArray(protocol),
        ["expression"] = expression,
        ["priority"] = 100,
        ["service"] = new JsonObject { ["id"] = RoutesFixture.AnotherUuid },
    });

    private static void AssertValid(string protocol, string expression) => ErrorAssert.Valid(Validate(protocol, expression));

    private static void AssertInvalid(string protocol, string expression) =>
        Assert.NotNull(Validate(protocol, expression).Errors?.GetTree("@entity"));
}
