using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Oracle;

public sealed class OracleFlattenedErrorTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact]
    public void Flattens_service_and_nested_route_errors_with_generated_ids() => AssertFlattened(
        """
        _format_version: "3.0"
        services:
          - name: echo
            url: http://echo:8080
            protocol: gopher
            routes:
              - name: bad-method
                paths:
                  - /ok
                methods:
                  - "get me"
          - name: no-host
            path: /only-a-path
        """,
        """
        [
          {"errors":[{"type":"field","message":"required field missing","field":"host"}],
           "entity_name":"no-host","entity_id":"60de8265-6836-55a8-9c76-7fca6719b157","entity_type":"service",
           "entity":{"name":"no-host","id":"60de8265-6836-55a8-9c76-7fca6719b157","path":"/only-a-path"}},
          {"errors":[{"type":"field","message":"invalid value: get me","field":"methods.1"}],
           "entity_name":"bad-method","entity_id":"891ac27b-25d5-5c79-a2f2-a18d9aa4af54","entity_type":"route",
           "entity":{"methods":["get me"],"name":"bad-method","id":"891ac27b-25d5-5c79-a2f2-a18d9aa4af54",
                     "service":{"id":"adbd70b3-4224-5183-a52a-179d7b34ab5b"},"paths":["/ok"]}}
        ]
        """,
        "{}");

    [Fact]
    public void Flattens_positional_uniqueness_errors_in_descending_order() => AssertFlattened(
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
        """
        [
          {"errors":[{"type":"entity","message":"uniqueness violation: 'services' entity with name set to 'c' already declared"}],
           "entity_name":"c","entity_id":"83ae76a9-9f2e-5175-8d65-ea589d9b73f1","entity_type":"service",
           "entity":{"name":"c","id":"83ae76a9-9f2e-5175-8d65-ea589d9b73f1","host":"d.test"}},
          {"errors":[{"type":"entity","message":"uniqueness violation: 'services' entity with name set to 'a' already declared"}],
           "entity_name":"a","entity_id":"72734e2a-702d-5711-b9ef-697178108ad8","entity_type":"service",
           "entity":{"name":"a","id":"72734e2a-702d-5711-b9ef-697178108ad8","host":"b.test"}},
          {"errors":[{"type":"entity","message":"uniqueness violation: 'routes' entity with name set to 'r' already declared"}],
           "entity_name":"r","entity_id":"da7ba03a-f1be-52d4-8a7e-c8f32640689a","entity_type":"route",
           "entity":{"name":"r","hosts":["y"],"id":"da7ba03a-f1be-52d4-8a7e-c8f32640689a"}}
        ]
        """,
        "{}");

    [Fact]
    public void Drops_errors_keyed_by_name_when_flattening() => AssertFlattened(
        """
        _format_version: "3.0"
        consumers:
          - username: a
            custom_id: x
          - username: b
            custom_id: x
        """,
        "[]",
        "{}");

    [Fact]
    public void Keeps_section_errors_that_cannot_be_flattened() => AssertFlattened(
        """
        _format_version: "3.0"
        services: 5
        """,
        "[]",
        """{services="expected an array"}""");

    [Fact]
    public void Renders_empty_arrays_as_empty_tables() => AssertFlattened(
        """
        _format_version: "3.0"
        services:
          - name: a
            tags: []
            port: 0.5
            routes: []
        """,
        """
        [
          {"errors":[{"type":"field","message":"expected an integer","field":"port"},{"type":"field","message":"required field missing","field":"host"}],
           "entity_name":"a","entity_tags":{},"entity_id":"72734e2a-702d-5711-b9ef-697178108ad8","entity_type":"service",
           "entity":{"port":0.5,"id":"72734e2a-702d-5711-b9ef-697178108ad8","name":"a","tags":{}}}
        ]
        """,
        "{}");

    private void AssertFlattened(string yaml, string expectedFlattened, string expectedMessageTable)
    {
        var result = _loader.ParseString(yaml);

        Assert.False(result.IsValid);
        var json = _loader.CreateFlattenedError(result.Errors!, result.Input!).ToJson();
        DeclarativeTestKit.SameJson(expectedFlattened, json["flattened_errors"]);
        Assert.Equal("declarative config is invalid: " + expectedMessageTable, json["message"]!.GetValue<string>());
        Assert.Equal(expectedMessageTable == "{}", json["fields"]!.AsObject().Count == 0);
    }
}
