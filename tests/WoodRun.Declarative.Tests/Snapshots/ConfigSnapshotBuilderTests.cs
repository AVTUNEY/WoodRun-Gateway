using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Export;
using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Snapshots;

namespace WoodRun.Declarative.Tests.Snapshots;

public sealed class ConfigSnapshotBuilderTests
{
    private const string Config = """
        _format_version: "3.0"
        services:
          - name: echo
            url: http://echo:8080/base
            enabled: false
            routes:
              - name: by-path
                paths:
                  - /echo
          - name: live
            host: live.test
        upstreams:
          - name: up1
            targets:
              - target: 10.0.0.1:80
        """;

    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact]
    public void Builds_typed_tables_with_lookups()
    {
        var snapshot = Build("_format_version: \"3.0\"\nservices:\n  - name: echo\n    url: http://echo:8080/base\n    routes:\n      - name: by-path\n        paths: [/echo]\n");

        var service = snapshot.Services.FindByEndpointKey("echo");
        Assert.NotNull(service);
        Assert.Equal("echo", service.Host);
        Assert.Equal(8080, service.Port);
        Assert.Same(service, snapshot.Services.FindById("adbd70b3-4224-5183-a52a-179d7b34ab5b"));
        Assert.Equal(service.Id, snapshot.Routes.FindByEndpointKey("by-path")!.Service!.Id);
        Assert.Equal("/base", snapshot.FindTable("services")!.FindJsonByEndpointKey("echo")!.Value.GetProperty("path").GetString());
        Assert.Single(snapshot.Workspaces.Rows);
        Assert.Equal(DeclarativeConfigLoader.DefaultWorkspaceId, snapshot.DefaultWorkspaceId);
    }

    [Fact]
    public void Starts_empty_with_the_empty_hash()
    {
        Assert.Equal(ConfigSnapshot.EmptyConfigurationHash, ConfigSnapshot.Empty.ConfigurationHash);
        Assert.All(ConfigSnapshot.Empty.Tables, static table => Assert.Equal(0, table.Count));
    }

    [Fact]
    public void Exports_the_declarative_form_without_disabled_entities()
    {
        var snapshot = Build(Config);
        var exporter = new DeclarativeExporter(_loader.Entities, _loader.KnownEntities);

        var exported = exporter.Export(snapshot);

        Assert.Equal("3.0", exported["_format_version"]!.GetValue<string>());
        Assert.False(exported["_transform"]!.GetValue<bool>());
        Assert.Single(exported["services"]!.AsArray());
        Assert.Null(exported["routes"]);
        Assert.Equal(exported["upstreams"]![0]!["id"]!.GetValue<string>(), exported["targets"]![0]!["upstream"]!.GetValue<string>());
        Assert.NotNull(exported["workspaces"]);
    }

    [Fact]
    public void Exports_every_entity_to_a_file_without_workspaces()
    {
        var snapshot = Build(Config);
        var exporter = new DeclarativeExporter(_loader.Entities, _loader.KnownEntities);

        var yaml = DeclarativeExporter.ToYaml(exporter.Export(snapshot, ExportOptions.File));

        Assert.StartsWith("_format_version: '3.0'\n_transform: false\n", yaml, StringComparison.Ordinal);
        Assert.DoesNotContain("workspaces:", yaml, StringComparison.Ordinal);
        Assert.Contains("  name: by-path\n", yaml, StringComparison.Ordinal);
        Assert.Contains("path_handling: v0", yaml, StringComparison.Ordinal);
        Assert.Contains("tags: ~", yaml, StringComparison.Ordinal);
        var reloaded = _loader.ParseString(yaml);
        Assert.True(reloaded.IsValid, reloaded.ErrorText);
        Assert.Equal(2, reloaded.Configuration!.EntitiesOf("services").Count);
    }

    private ConfigSnapshot Build(string yaml)
    {
        var result = _loader.ParseString(yaml);
        Assert.True(result.IsValid, result.ErrorText);
        return ConfigSnapshotBuilder.Build(result.Configuration!, _loader.Entities);
    }
}
