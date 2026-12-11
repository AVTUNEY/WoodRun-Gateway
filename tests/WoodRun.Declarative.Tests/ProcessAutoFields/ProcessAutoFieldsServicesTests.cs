using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.ProcessAutoFields.SelectProcessing;

namespace WoodRun.Declarative.Tests.ProcessAutoFields;

public sealed class ProcessAutoFieldsServicesTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "accepts an empty list")]
    public void Accepts_an_empty_list() => Same(_loader, """
        _format_version: "1.1"
        services:
        """, Config(("services", new JsonArray())));

    [Fact(DisplayName = "accepts entities")]
    public void Accepts_entities() => Same(_loader, """
        _format_version: "1.1"
        services:
        - name: foo
          host: example.com
          protocol: https
          enabled: true
          _comment: my comment
          _ignore:
          - foo: bar
        - name: bar
          host: example.test
          port: 3000
          _comment: my comment
          _ignore:
          - foo: bar
        """, Config(("services", new JsonArray(
            ServiceWith("""{"name":"foo","protocol":"https","host":"example.com","_comment":"my comment","_ignore":[{"foo":"bar"}]}"""),
            ServiceWith("""{"name":"bar","host":"example.test","port":3000,"_comment":"my comment","_ignore":[{"foo":"bar"}]}""")))));

    [Fact(DisplayName = "allows url shorthand")]
    public void Allows_url_shorthand() => Same(_loader, """
        _format_version: "1.1"
        services:
        - name: foo
          url: https://example.com:8000/hello/world
        """, Config(("services", new JsonArray(
            ServiceWith("""{"name":"foo","protocol":"https","host":"example.com","port":8000,"path":"/hello/world"}""")))));
}
