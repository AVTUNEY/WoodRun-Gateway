using WoodRun.Declarative.Errors;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Tests.Errors;

public sealed class DeclarativeErrorTests
{
    [Fact]
    public void Builds_the_code_14_envelope()
    {
        var errors = new ErrorTree();
        errors.Set("_format_version", "required field missing");

        var json = DeclarativeError.Create(errors).ToJson();

        DeclarativeTestKit.SameJson(
            """
            {"code":14,"name":"invalid declarative configuration",
             "message":"declarative config is invalid: {_format_version=\"required field missing\"}",
             "fields":{"_format_version":"required field missing"}}
            """,
            json);
    }

    [Fact]
    public void Renders_the_array_part_then_sorted_keys_then_sparse_indexes()
    {
        var errors = new ErrorTree();
        var list = new ErrorTree();
        list.Set(1, "first");
        list.Set(2, "second");
        list.Set(4, "fourth");
        list.Set("zeta", "z");
        list.Set("alpha", "a");
        errors.Set("b", list);
        errors.Set("a", new ErrorTree());

        DeclarativeTestKit.Message("""{a={},b={"first","second",alpha="a",zeta="z",[4]="fourth"}}""", errors);
    }

    [Theory]
    [InlineData("@entity", "[\"@entity\"]=\"x\"")]
    [InlineData("end", "[\"end\"]=\"x\"")]
    [InlineData("with-dash", "[\"with-dash\"]=\"x\"")]
    [InlineData("snake_case1", "snake_case1=\"x\"")]
    public void Quotes_keys_that_are_not_lua_identifiers(string key, string expected)
    {
        var errors = new ErrorTree();
        errors.Set(key, "x");

        DeclarativeTestKit.Message("{" + expected + "}", errors);
    }

    [Theory]
    [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [InlineData("back\\slash", "\"back\\\\slash\"")]
    [InlineData("two\nlines", "[[two\nlines]]")]
    [InlineData("\nleading", "[[\n\nleading]]")]
    [InlineData("has ]] inside", "[=[has ]] inside]=]")]
    [InlineData("ends with ]", "[=[ends with ]]=]")]
    [InlineData("tab\there", "\"tab\\9here\"")]
    [InlineData("cr\r1", "\"cr\\0131\"")]
    public void Quotes_strings_like_penlight(string text, string expected)
    {
        var errors = new ErrorTree();
        errors.Set(1, text);

        DeclarativeTestKit.Message("{" + expected + "}", errors);
    }

    [Fact]
    public void Wraps_parse_failures_under_the_error_key() =>
        Assert.Equal(
            """declarative config is invalid: {error="failed parsing declarative configuration: expected an object"}""",
            DeclarativeError.ParseFailure("failed parsing declarative configuration: expected an object").Message);
}
