using WoodRun.Core;
using WoodRun.Schema.Tests.Entities.Services;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesSchemaTests
{
    [Theory(DisplayName = "validates a valid route")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Validates_a_valid_route(RouterFlavor flavor)
    {
        var routes = RoutesFixture.Routes(flavor);
        var route = EntityTestSchemas.Insert(routes, $$"""
            {
              "id": "{{RoutesFixture.AValidUuid}}", "name": "my_route", "protocols": ["http"], "methods": ["GET", "POST"],
              "hosts": ["example.com"], "headers": { "location": ["location-1"] }, "paths": ["/ovo"], "regex_priority": 1,
              "strip_path": false, "preserve_host": true, "service": { "id": "{{RoutesFixture.AnotherUuid}}" }
            }
            """);

        Assert.NotNull(route["created_at"]);
        Assert.True(JsonNode.DeepEquals(route["created_at"], route["updated_at"]));
        ErrorAssert.Valid(routes.Validate(route));
        TestJson.Equal("false", route["strip_path"]);
    }

    [Theory(DisplayName = "it does not fail when service is null")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void It_does_not_fail_when_service_is_null(RouterFlavor flavor) =>
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, """{"service": null, "paths": ["/"]}"""));

    [Theory(DisplayName = "it does not fail when service is missing")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void It_does_not_fail_when_service_is_missing(RouterFlavor flavor) =>
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, """{"paths": ["/"]}"""));

    [Theory(DisplayName = "fails when service.id is null")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Fails_when_service_id_is_null(RouterFlavor flavor)
    {
        var result = RoutesFixture.InsertAndValidate(flavor, """{"service": {"id": null}, "paths": ["/"]}""");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["service"]);
    }

    [Theory(DisplayName = "fails when protocol is missing")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Fails_when_protocol_is_missing(RouterFlavor flavor)
    {
        var result = RoutesFixture.InsertAndValidate(flavor, """{"protocols": null}""");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["protocols"]);
    }

    [Theory(DisplayName = "fails given an invalid method")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Fails_given_an_invalid_method(RouterFlavor flavor)
    {
        var result = RoutesFixture.InsertAndValidate(flavor, """{"protocols": ["http"], "methods": ["get"]}""");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!["methods"]);
    }

    [Theory(DisplayName = "missing method, host, headers, path & service produces error")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Missing_method_host_headers_path_and_service_produces_error(RouterFlavor flavor)
    {
        var service = $$"""{"id": "{{RoutesFixture.ServiceId}}"}""";

        ErrorAssert.Invalid(RoutesFixture.InsertAndValidate(flavor, """{"protocols": ["http"]}"""));
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": ["http"], "service": {{service}}, "methods": ["GET"]}"""));
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": ["http"], "service": {{service}}, "hosts": ["x.y"]}"""));
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": ["http"], "service": {{service}}, "paths": ["/foo"]}"""));
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(
            flavor,
            $$"""{"protocols": ["http"], "service": {{service}}, "headers": {"location": ["location-1"]} }"""));
    }

    [Theory(DisplayName = "invalid protocols produces error")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Invalid_protocols_produces_error(RouterFlavor flavor)
    {
        Assert.NotNull(RoutesFixture.InsertAndValidate(flavor, """{"protocols": []}""").Errors!["protocols"]);
        Assert.NotNull(RoutesFixture.InsertAndValidate(flavor, """{"protocols": ["ftp"]}""").Errors!["protocols"]);
    }

    [Theory(DisplayName = "conflicting protocols produces error")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Conflicting_protocols_produces_error(RouterFlavor flavor)
    {
        foreach (var protocols in new[] { "[\"http\", \"tcp\"]", "[\"http\", \"tls\"]", "[\"https\", \"tcp\"]", "[\"https\", \"tls\"]" })
        {
            var result = RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": {{protocols}}}""");
            Assert.Equal(
                "these sets are mutually exclusive: ('http', 'https'), ('tcp', 'tls', 'udp')",
                result.Errors!.GetMessage("protocols"));
        }
    }

    [Theory(DisplayName = "invalid https_redirect_status_code produces error")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Invalid_https_redirect_status_code_produces_error(RouterFlavor flavor) =>
        Assert.NotNull(RoutesFixture.InsertAndValidate(flavor, """{"protocols": ["http"], "https_redirect_status_code": 404}""")
            .Errors!["https_redirect_status_code"]);

    [Theory(DisplayName = "produces defaults")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Produces_defaults(RouterFlavor flavor)
    {
        var routes = RoutesFixture.Routes(flavor);
        var route = EntityTestSchemas.Insert(routes, """
            {"protocols": ["http"], "service": {"id": "5abfe322-9fc1-4e0e-bfa3-007f5b9ac4b4"}, "paths": ["/foo"]}
            """);

        ErrorAssert.Valid(routes.Validate(route));
        Assert.Matches(ServicesTests.UuidShape(), (string)route["id"]!);
        foreach (var name in new[] { "name", "methods", "hosts", "headers" })
        {
            Assert.True(route.ContainsKey(name) && route[name] is null, name);
        }

        TestJson.Equal("""["http"]""", route["protocols"]);
        TestJson.Equal("""["/foo"]""", route["paths"]);
        TestJson.Equal("0", route["regex_priority"]);
        TestJson.Equal("true", route["strip_path"]);
        TestJson.Equal("false", route["preserve_host"]);
        TestJson.Equal("426", route["https_redirect_status_code"]);
    }

    [Theory(DisplayName = "validates the foreign key in entities")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Validates_the_foreign_key_in_entities(RouterFlavor flavor)
    {
        var result = RoutesFixture.InsertAndValidate(flavor, """{"protocols": ["http"], "paths": ["/foo"], "service": {"id": "blergh"}}""");

        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors!.GetTree("service")?["id"]);
    }

    [Theory(DisplayName = "gives access to foreign schemas")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Gives_access_to_foreign_schemas(RouterFlavor flavor)
    {
        var routes = RoutesFixture.Routes(flavor);
        var service = routes.FieldsByName["service"];

        var foreign = routes.Registry.Get(service.Reference!);
        Assert.NotNull(foreign);
        Assert.NotEmpty(foreign.Fields);
    }

    [Theory(DisplayName = "errors for not-normalized prefix path")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Errors_for_not_normalized_prefix_path(RouterFlavor flavor)
    {
        var expectations = new (string Path, string? Normalized)[] { ("/%c3%A4", "/ä"), ("/%20", "/ "), ("/%25", null) };
        foreach (var (path, normalized) in expectations)
        {
            var result = RoutesFixture.Validate(flavor, new JsonObject { ["paths"] = new JsonArray(path), ["protocols"] = new JsonArray("http") });
            var message = result.Errors?.GetTree("paths")?.GetMessage(1);
            Assert.Equal(normalized is null ? null : "non-normalized path, consider use '" + normalized + "' instead", message);
        }
    }
}
