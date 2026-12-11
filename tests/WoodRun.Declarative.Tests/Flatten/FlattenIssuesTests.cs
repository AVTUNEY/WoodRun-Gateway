using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenIssuesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "fixes #5750 - misleading error messages", Skip = SkipReasons.PluginSchemas)]
    public void Fixes_5750_misleading_error_messages()
    {
    }

    [Fact(DisplayName = "fixes #5920 - validation error on valid input", Skip = SkipReasons.PluginSchemas)]
    public void Fixes_5920_validation_error_on_valid_input()
    {
    }

    [Fact(DisplayName = "fixes #7696 - incorrect foreign reference type produce useful error message")]
    public void Fixes_7696_incorrect_foreign_reference_type_produce_useful_error_message()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "2.1"

            services:
            - name: my-service-1
              url: http://localhost:8001/status
              routes:
              - name: my-route-1
                service:
                  id: "769bdf51-16df-5476-9830-ef26800b5448"
                paths:
                - /status
            """));

        DeclarativeTestKit.Errors(
            """{"routes":{"my-route-1":["invalid reference 'service: {\"id\":\"769bdf51-16df-5476-9830-ef26800b5448\"}' (no such entry in 'services')"]}}""",
            result.Errors);
    }

    [Fact(DisplayName = "fixes #7620 - yaml anchors work as expected", Skip = SkipReasons.PluginSchemas)]
    public void Fixes_7620_yaml_anchors_work_as_expected()
    {
    }

    [Fact(DisplayName = "yaml anchors work as expected (core entities)")]
    public void Yaml_anchors_work_with_core_entities()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
              - name: service1
                url: http://example.com
                routes:
                  - &route
                    strip_path: false
                    paths:
                      - /foo
              - name: service2
                url: http://example.com
                routes:
                  - *route
            """));

        Assert.Null(result.Errors);
        Assert.Equal(2, result.Entities!["routes"].Count);
    }
}
