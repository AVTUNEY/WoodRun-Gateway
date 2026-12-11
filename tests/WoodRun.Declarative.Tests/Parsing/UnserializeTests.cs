using WoodRun.Declarative.Loading;

namespace WoodRun.Declarative.Tests.Parsing;

public sealed class UnserializeTests
{
    [Theory]
    [InlineData("v: yes", "true")]
    [InlineData("v: Off", "false")]
    [InlineData("v: ~", "null")]
    [InlineData("v:", "null")]
    [InlineData("v: 0755", "493")]
    [InlineData("v: 089", "89")]
    [InlineData("v: 0x1F", "31")]
    [InlineData("v: 0b101", "5")]
    [InlineData("v: 1:30", "90")]
    [InlineData("v: 1_000", "1000")]
    [InlineData("v: 2.5e1", "25")]
    [InlineData("v: '3.0'", "\"3.0\"")]
    [InlineData("v: 3.0", "3")]
    [InlineData("v: !!str 42", "\"42\"")]
    [InlineData("v: hello", "\"hello\"")]
    public void Resolves_plain_scalars_like_lyaml(string yaml, string expected) =>
        DeclarativeTestKit.SameJson("{\"v\":" + expected + "}", DeclarativeTestKit.Yaml(yaml));

    [Fact]
    public void Merges_keys_that_are_not_set_yet()
    {
        var config = DeclarativeTestKit.Yaml("""
            base: &base
              a: 1
              b: 2
            child:
              b: 3
              <<: *base
            """);

        DeclarativeTestKit.SameJson("""{"b":3,"a":1}""", config["child"]);
    }

    [Fact]
    public void Tries_json_first_and_hashes_the_raw_text()
    {
        var result = DeclarativeConfigLoader.Unserialize("""{"_format_version":"3.0"}""");

        Assert.True(result.IsValid);
        Assert.Equal("3.0", result.Config!["_format_version"]!.GetValue<string>());
        Assert.Equal("99dfc9682094be67032e234e30455f54", result.Hash);
    }

    [Theory]
    [InlineData("hello", null, "failed parsing declarative configuration: expected an object")]
    [InlineData("", null, "failed parsing declarative configuration: expected an object")]
    [InlineData("- a\n- b\n", null, "failed parsing declarative configuration: expected an object")]
    [InlineData("{}", "config.txt", "unknown file type: config.txt. (Accepted types: json, yaml)")]
    public void Reports_inputs_that_are_not_a_table(string text, string? fileName, string expected) =>
        Assert.Equal(expected, DeclarativeConfigLoader.Unserialize(text, fileName).Error);

    [Fact]
    public void Accepts_an_empty_array_as_an_empty_table() =>
        Assert.Empty(DeclarativeConfigLoader.Unserialize("[]").Config!);

    [Fact]
    public void Reports_an_identical_configuration_when_the_hash_matches()
    {
        var loader = DeclarativeTestKit.CreateLoader();
        var text = "_format_version: \"3.0\"\n";
        var hash = DeclarativeConfigLoader.Unserialize(text).Hash;

        var result = loader.ParseString(text, oldHash: hash);

        Assert.Equal(DeclarativeConfigLoader.IdenticalConfiguration, result.Errors!.GetMessage("error"));
    }
}
