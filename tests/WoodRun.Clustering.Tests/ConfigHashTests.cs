using WoodRun.Clustering.Hashing;

namespace WoodRun.Clustering.Tests;

public sealed class ConfigHashTests
{
    private const string EmptyTableHash = "2da3c26e4dbd6dd6ea3ab60a3dd7fb3e";
    private const string EmptyCollectionHash = "99914b932bd37a50b983c5e7c90ae93b";

    [Fact]
    public void Calculate_Nothing_ReturnsTheEmptyHash() => Assert.Equal(ConfigHash.Empty, ConfigHash.Calculate(null).Config);

    [Theory]
    [InlineData("10", "d3d9446802a44259755d38e6d163e820")]
    [InlineData("0.9", "a894124cc6d5c5c71afe060d5dde0762")]
    [InlineData("\"\"", "d41d8cd98f00b204e9800998ecf8427e")]
    [InlineData("\"hello\"", "5d41402abc4b2a76b9719d911017c592")]
    [InlineData("false", "68934a3e9455fa72420237eb05902327")]
    [InlineData("true", "b326b5062b2f0e69046810717534cb09")]
    public void Calculate_Scalar_HashesItsText(string json, string expected)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            Assert.Equal(expected, ConfigHash.Calculate(JsonNode.Parse(json)).Config);
        }
    }

    [Fact]
    public void Hash_NullInsideATable_IsWrittenAsNullMarker() =>
        Assert.Equal(ConfigHash.Hash(JsonNode.Parse("""{"k":"/null/"}""")), ConfigHash.Hash(JsonNode.Parse("""{"k":null}""")));

    [Fact]
    public void Calculate_EmptyTable_FillsMissingPartsWithTheEmptyHash()
    {
        var hashes = ConfigHash.Calculate(new JsonObject());

        Assert.Equal(EmptyTableHash, hashes.Config);
        Assert.Equal(Parts(EmptyTableHash, ConfigHash.Empty, ConfigHash.Empty, ConfigHash.Empty, ConfigHash.Empty, ConfigHash.Empty), hashes.Parts);
    }

    [Fact]
    public void Calculate_RoutesServicesAndPlugins_HashesEachPart()
    {
        var hashes = ConfigHash.Calculate(JsonNode.Parse("""{"routes":[],"services":[],"plugins":[]}"""));

        Assert.Equal("81aac97a81ad03c0cf0b36663806488e", hashes.Config);
        Assert.Equal(Parts("81aac97a81ad03c0cf0b36663806488e", EmptyCollectionHash, EmptyCollectionHash, EmptyCollectionHash, ConfigHash.Empty, ConfigHash.Empty), hashes.Parts);
    }

    [Fact]
    public void Calculate_UpstreamsAndTargets_HashesEachPart()
    {
        var hashes = ConfigHash.Calculate(JsonNode.Parse("""{"upstreams":[],"targets":[]}"""));

        Assert.Equal("4d60dd9998ea4314039da5ca2f1db96f", hashes.Config);
        Assert.Equal(Parts("4d60dd9998ea4314039da5ca2f1db96f", ConfigHash.Empty, ConfigHash.Empty, ConfigHash.Empty, EmptyCollectionHash, EmptyCollectionHash), hashes.Parts);
    }

    [Fact]
    public void Calculate_ComplexTable_MatchesTheReferenceHash()
    {
        var config = ComplexTable();

        for (var attempt = 0; attempt < 10; attempt++)
        {
            Assert.Equal("675ff4b6b1c8cefa5198284110786ad0", ConfigHash.Calculate(config).Config);
        }
    }

    private static JsonObject ComplexTable()
    {
        var plugins = JsonNode.Parse("""
            [
              {"name":"0","config":{"param":"value"}},
              {"name":"1","config":{"param":["v1","v2","v3","v4","v5","v6"]}},
              {"name":"2","config":{"param":["v1","v2","v3","v4","v5"]}},
              {"name":"3","config":{"param":["v1","v2","v3","v4"]}},
              {"name":"4","config":{"param":["v1","v2","v3"]}},
              {"name":"5","config":{"param":["v1","v2"]}},
              {"name":"6","config":{"param":["v1"]}},
              {"name":"7","config":{"param":{}}},
              {"name":"8","config":{"param":"value","array":["v1","v2","v3","v4","v5","v6"]}},
              {"name":"9","config":{"bool1":true,"bool2":false,"number":1,"double":1.1,"empty":{},"null":null,
                                    "string":"test","hash":{"k":"v"},"array":["v1","v2","v3","v4","v5","v6"]}}
            ]
            """);
        var consumers = new JsonArray();
        for (var index = 1; index <= 1000; index++)
        {
            consumers.Add(new JsonObject { ["username"] = $"user-{index}" });
        }

        return new JsonObject { ["plugins"] = plugins, ["consumers"] = consumers };
    }

    private static Dictionary<string, string> Parts(string config, string routes, string services, string plugins, string upstreams, string targets) => new()
    {
        ["config"] = config,
        ["routes"] = routes,
        ["services"] = services,
        ["plugins"] = plugins,
        ["upstreams"] = upstreams,
        ["targets"] = targets,
    };
}
