using WoodRun.Declarative.Errors;
using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Oracle;

public sealed class OracleErrorTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact]
    public void Rejects_an_unsupported_format_version() => AssertEnvelope(
        """
        _format_version: "9.9"
        services: []
        """,
        """{"_format_version":"expected one of: 1.1, 2.1, 3.0"}""",
        """{_format_version="expected one of: 1.1, 2.1, 3.0"}""");

    [Fact]
    public void Requires_a_format_version() => AssertEnvelope(
        "services: []\n",
        """{"_format_version":"required field missing"}""",
        """{_format_version="required field missing"}""");

    [Fact]
    public void Reports_a_dangling_reference_under_the_route_name() => AssertEnvelope(
        """
        _format_version: "3.0"
        routes:
          - name: orphan
            paths:
              - /orphan
            service: does-not-exist
        """,
        """{"routes":{"orphan":["invalid reference 'service: does-not-exist' (no such entry in 'services')"]}}""",
        """{routes={orphan={"invalid reference 'service: does-not-exist' (no such entry in 'services')"}}}""");

    [Fact]
    public void Reports_an_unknown_service_field() => AssertEnvelope(
        """
        _format_version: "3.0"
        services:
          - name: echo
            url: http://echo:8080
            not_a_field: true
        """,
        """{"services":[{"not_a_field":"unknown field"}]}""",
        """{services={{not_a_field="unknown field"}}}""");

    [Fact]
    public void Reports_a_nested_route_path_error() => AssertEnvelope(
        """
        _format_version: "3.0"
        services:
          - name: echo
            url: http://echo:8080
            routes:
              - name: bad-path
                paths:
                  - no-leading-slash
        """,
        """{"services":[{"routes":[{"paths":["should start with: / (fixed path) or ~/ (regex path)"]}]}]}""",
        """{services={{routes={{paths={"should start with: / (fixed path) or ~/ (regex path)"}}}}}}""");

    [Fact]
    public void Renders_sparse_entity_errors_with_explicit_indexes() => AssertEnvelope(
        """
        _format_version: "3.0"
        services:
          - name: a
            host: a.test
          - name: b
            host: b.test
            port: 999999
          - name: c
            host: c.test
          - name: d
            host: d.test
            retries: -1
            routes:
              - name: r1
                hosts: ["x.test"]
                paths: ["bad"]
                methods: ["get me"]
        """,
        """{"services":[null,{"port":"value should be between 0 and 65535"},null,{"retries":"value should be between 0 and 32767","routes":[{"methods":["invalid value: get me"],"paths":["should start with: / (fixed path) or ~/ (regex path)"]}]}]}""",
        """{services={[2]={port="value should be between 0 and 65535"},[4]={retries="value should be between 0 and 32767",routes={{methods={"invalid value: get me"},paths={"should start with: / (fixed path) or ~/ (regex path)"}}}}}}""");

    [Fact]
    public void Reports_duplicate_endpoint_keys_by_position() => AssertEnvelope(
        """
        _format_version: "3.0"
        services:
          - name: a
            host: a.test
          - name: a
            host: b.test
          - name: c
            host: c.test
          - name: c
            host: d.test
        routes:
          - name: r
            hosts: ["x"]
          - name: r
            hosts: ["y"]
        """,
        """{"routes":[null,"uniqueness violation: 'routes' entity with name set to 'r' already declared"],"services":[null,"uniqueness violation: 'services' entity with name set to 'a' already declared",null,"uniqueness violation: 'services' entity with name set to 'c' already declared"]}""",
        """{routes={[2]="uniqueness violation: 'routes' entity with name set to 'r' already declared"},services={[2]="uniqueness violation: 'services' entity with name set to 'a' already declared",[4]="uniqueness violation: 'services' entity with name set to 'c' already declared"}}""");

    [Fact]
    public void Keeps_only_the_last_unique_field_violation_of_an_entity() => AssertEnvelope(
        """
        _format_version: "3.0"
        consumers:
          - username: a
            custom_id: x
          - username: b
            custom_id: x
          - username: c
            custom_id: y
          - username: d
            custom_id: y
        """,
        """{"consumers":{"d":"uniqueness violation: 'consumers' entity with custom_id set to 'y' already declared"}}""",
        """{consumers={d="uniqueness violation: 'consumers' entity with custom_id set to 'y' already declared"}}""");

    [Fact]
    public void Reports_parse_failures_under_the_error_key()
    {
        var result = _loader.ParseString("hello");

        Assert.False(result.IsValid);
        var error = DeclarativeError.Create(result.Errors!);
        DeclarativeTestKit.SameJson("""{"error":"failed parsing declarative configuration: expected an object"}""", error.ToJson()["fields"]);
        Assert.Equal("""declarative config is invalid: {error="failed parsing declarative configuration: expected an object"}""", error.Message);
    }

    [Fact]
    public void Reports_yaml_syntax_errors_with_line_and_column()
    {
        var result = _loader.ParseString("_format_version: \"3.0\"\nservices:\n  - name: a\n   host: x\n");

        Assert.Equal("failed parsing declarative configuration: 4:4: did not find expected '-' indicator", result.Errors!.GetMessage("error"));
    }

    private void AssertEnvelope(string yaml, string fields, string message)
    {
        var result = _loader.ParseString(yaml);

        Assert.False(result.IsValid);
        var json = DeclarativeError.Create(result.Errors!).ToJson();
        Assert.Equal(14, json["code"]!.GetValue<int>());
        Assert.Equal("invalid declarative configuration", json["name"]!.GetValue<string>());
        DeclarativeTestKit.SameJson(fields, json["fields"]);
        Assert.Equal("declarative config is invalid: " + message, json["message"]!.GetValue<string>());
    }
}
