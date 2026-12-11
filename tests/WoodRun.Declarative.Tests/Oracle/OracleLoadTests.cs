using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Parsing;
using WoodRun.Declarative.Snapshots;

namespace WoodRun.Declarative.Tests.Oracle;

public sealed class OracleLoadTests
{
    private const string Config = """
        _format_version: "3.0"
        services:
          - name: echo
            url: http://echo:8080/base
            retries: 3
            tags:
              - team-a
            routes:
              - name: by-path
                paths:
                  - /echo
                methods:
                  - GET
        upstreams:
          - name: up1
            targets:
              - target: 10.0.0.1:80
        certificates: []
        consumers:
          - username: alice

        """;

    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact]
    public void Generates_the_same_ids_as_the_reference_gateway()
    {
        var configuration = Load();

        Assert.Contains("adbd70b3-4224-5183-a52a-179d7b34ab5b", configuration.EntitiesOf("services").Keys);
        Assert.Contains("14affc3f-14d3-5af2-a753-108a512c3d8f", configuration.EntitiesOf("routes").Keys);
        Assert.Contains("85b92587-e1f9-522f-9495-6e2d3b1f379e", configuration.EntitiesOf("upstreams").Keys);
        Assert.Contains("5b87a0b8-0097-5332-95ad-aff4b440f7bf", configuration.EntitiesOf("targets").Keys);
        Assert.Contains("b32379d9-3d28-5683-a79c-72139be6e34f", configuration.EntitiesOf("consumers").Keys);
        Assert.Contains(DeclarativeConfigLoader.DefaultWorkspaceId, configuration.EntitiesOf("workspaces").Keys);
    }

    [Fact]
    public void Hashes_the_configuration_text_with_md5()
    {
        Assert.Equal("e6065e9a2c6119c77729f706fa1aa458", Load().Hash);
        Assert.Equal("e6065e9a2c6119c77729f706fa1aa458", ConfigSnapshotBuilder.Build(Load(), _loader.Entities).ConfigurationHash);
    }

    [Fact]
    public void Hashes_a_parsed_table_with_md5_of_its_flattened_form()
    {
        var result = _loader.ParseTable(DeclarativeTestKit.Yaml(Config));

        Assert.True(result.IsValid, result.ErrorText);
        Assert.Matches("^[0-9a-f]{32}$", result.Configuration!.Hash);
        Assert.NotEqual("e6065e9a2c6119c77729f706fa1aa458", result.Configuration.Hash);
    }

    [Fact]
    public void Reports_the_empty_hash_for_a_configuration_without_entities()
    {
        var result = _loader.ParseString("""{"_format_version":"3.0"}""");

        Assert.Equal(ConfigurationHash.Empty, ConfigSnapshotBuilder.Build(result.Configuration!, _loader.Entities).ConfigurationHash);
    }

    [Fact]
    public void Links_nested_entities_to_their_parents()
    {
        var configuration = Load();

        DeclarativeTestKit.SameJson("""{"id":"adbd70b3-4224-5183-a52a-179d7b34ab5b"}""", configuration.EntitiesOf("routes").Values.Single()["service"]);
        DeclarativeTestKit.SameJson("""{"id":"85b92587-e1f9-522f-9495-6e2d3b1f379e"}""", configuration.EntitiesOf("targets").Values.Single()["upstream"]);
    }

    private DeclarativeConfiguration Load()
    {
        var result = _loader.ParseString(Config);
        Assert.True(result.IsValid, result.ErrorText);
        return result.Configuration!;
    }
}
