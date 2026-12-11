using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.Flatten.ExpectedEntities;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            """));

        Idempotent.Same("{}", result.Entities);
    }

    [Fact(DisplayName = "accepts entities")]
    public void Accepts_entities()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            - name: foo
              host: example.com
              protocol: https
              enabled: false
              _comment: my comment
              _ignore:
              - foo: bar
            - name: bar
              host: example.test
              port: 3000
              _comment: my comment
              _ignore:
              - foo: bar
              tags: [hello, world]
            """));

        Idempotent.Same(Entities(("services",
        [
            ServiceWith("""{"name":"bar","host":"example.test","port":3000,"tags":["hello","world"]}"""),
            ServiceWith("""{"name":"foo","host":"example.com","protocol":"https","enabled":false}"""),
        ])), result.Entities);
    }

    [Fact(DisplayName = "accepts field names with the same name as entities")]
    public void Accepts_field_names_with_the_same_name_as_entities()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            routes:
            - name: foo
              path_handling: v0
              protocols: ["tls"]
              snis:
              - "example.com"
            """));

        Idempotent.Same(Entities(("routes",
        [
            RouteWith("""{"name":"foo","protocols":["tls"],"snis":["example.com"]}"""),
        ])), result.Entities);
    }

    [Fact(DisplayName = "allows url shorthand")]
    public void Allows_url_shorthand()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: "1.1"
            services:
            - name: foo
              url: https://example.com:8000/hello/world
            """));

        Idempotent.Same(Entities(("services",
        [
            ServiceWith("""{"name":"foo","protocol":"https","host":"example.com","port":8000,"path":"/hello/world"}"""),
        ])), result.Entities);
    }
}
