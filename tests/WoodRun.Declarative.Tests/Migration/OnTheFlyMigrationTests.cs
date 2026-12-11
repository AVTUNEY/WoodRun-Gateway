using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Tests.Flatten;

namespace WoodRun.Declarative.Tests.Migration;

public sealed class OnTheFlyMigrationTests
{
    private const string TopLevelRoutes = """
        _format_version: "{0}"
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
        routes:
        - name: foo
          path_handling: v0
          protocols: ["https"]
          paths: ["/regex.+", "/prefix" ]
          snis:
          - "example.com"
          service: foo
        """;

    private const string NestedRoutes = """
        _format_version: "{0}"
        services:
        - name: foo
          host: example.com
          protocol: https
          enabled: false
          _comment: my comment
          _ignore:
          - foo: bar
          routes:
          - name: foo
            path_handling: v0
            protocols: ["https"]
            paths: ["/regex.+", "/prefix" ]
            snis:
            - "example.com"
        - name: bar
          host: example.test
          port: 3000
          _comment: my comment
          _ignore:
          - foo: bar
          tags: [hello, world]
        """;

    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Theory(DisplayName = "routes handling for format version")]
    [InlineData("1.1")]
    [InlineData("2.1")]
    [InlineData("3.0")]
    public void Routes_handling_for_format_version(string formatVersion)
    {
        foreach (var template in new[] { TopLevelRoutes, NestedRoutes })
        {
            var result = _loader.ParseString(template.Replace("{0}", formatVersion, StringComparison.Ordinal));
            Assert.True(result.IsValid, result.ErrorText);
            var sorted = Idempotent.Of(new OrderedDictionary<string, OrderedDictionary<string, JsonObject>>(
                result.Configuration!.Entities.Select(static pair => KeyValuePair.Create(pair.Key, new OrderedDictionary<string, JsonObject>(pair.Value)))));

            AssertService(sorted["services"]![0]!, "bar", "example.test", "http", 3000, enabled: true);
            AssertService(sorted["services"]![1]!, "foo", "example.com", "https", 80, enabled: false);
            var route = sorted["routes"]![0]!;
            Assert.Equal("foo", route["name"]!.GetValue<string>());
            DeclarativeTestKit.SameJson("""["https"]""", route["protocols"]);
            var expectedPaths = formatVersion == "3.0" ? """["/prefix","/regex.+"]""" : """["/prefix","~/regex.+"]""";
            DeclarativeTestKit.SameJson(expectedPaths, route["paths"]);
        }
    }

    [Fact(DisplayName = "validation should happens after migration")]
    public void Validation_should_happens_after_migration()
    {
        var result = _loader.ParseString("""
            _format_version: "2.1"
            services:
            - name: foo
              host: example.com
              protocol: https
              enabled: false
              _comment: my comment
            - name: bar
              host: example.test
              port: 3000
              _comment: my comment
              routes:
              - name: foo
                path_handling: v0
                protocols: ["https"]
                paths: ["/regex.+(", "/prefix" ]
                snis:
                - "example.com"
            """);

        Assert.False(result.IsValid);
        Assert.Contains("invalid regex:", result.ErrorText, StringComparison.Ordinal);
        Assert.Contains("/regex.+(", result.ErrorText, StringComparison.Ordinal);
        Assert.Contains("missing closing parenthesis", result.ErrorText, StringComparison.Ordinal);
    }

    private static void AssertService(JsonNode service, string name, string host, string protocol, int port, bool enabled)
    {
        Assert.Equal(name, service["name"]!.GetValue<string>());
        Assert.Equal(host, service["host"]!.GetValue<string>());
        Assert.Equal(protocol, service["protocol"]!.GetValue<string>());
        Assert.Equal(port, service["port"]!.GetValue<double>());
        Assert.Equal(enabled, service["enabled"]!.GetValue<bool>());
    }
}
