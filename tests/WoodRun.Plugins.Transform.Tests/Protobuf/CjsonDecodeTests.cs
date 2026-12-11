using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Transform.Tests.Protobuf;

public sealed class CjsonDecodeTests
{
    [Theory]
    [InlineData("""{"message":"invalid}""", "Expected value but found unexpected end of string at character 21")]
    [InlineData("", "Expected value but found T_END at character 1")]
    [InlineData("""{"a":1,}""", "Expected object key string but found T_OBJ_END at character 8")]
    [InlineData("[1 2]", "Expected comma or array end but found T_NUMBER at character 4")]
    [InlineData("""{"a" 1}""", "Expected colon but found T_NUMBER at character 6")]
    [InlineData("""{"a":1} x""", "Expected the end but found invalid token at character 9")]
    [InlineData("tru", "Expected value but found invalid token at character 1")]
    [InlineData("""
        "\q"
        """, "Expected value but found invalid escape code at character 2")]
    [InlineData("""
        "\ud800"
        """, "Expected value but found invalid unicode escape code at character 2")]
    [InlineData("-", "Expected value but found invalid number at character 1")]
    [InlineData("\0a", "JSON parser does not support UTF-16 or UTF-32")]
    public void Reports_errors_like_lua_cjson(string json, string error) =>
        Assert.Equal(error, CjsonText.DecodeByteStrings(Encoding.Latin1.GetBytes(json)).Error);

    [Fact]
    public void Limits_nesting_depth() =>
        Assert.Equal("Found too many nested data structures (1001) at character 1001", CjsonText.DecodeByteStrings(Encoding.ASCII.GetBytes(new string('[', 1001))).Error);

    [Fact]
    public void Decodes_unicode_escapes_into_utf8_byte_strings()
    {
        var value = CjsonText.DecodeByteStrings("\"\\u00e9\\ud83d\\ude00\""u8).Value!.GetValue<string>();

        Assert.Equal([0xC3, 0xA9, 0xF0, 0x9F, 0x98, 0x80], Encoding.Latin1.GetBytes(value));
    }

    [Fact]
    public void Accepts_the_numbers_strtod_accepts()
    {
        var values = CjsonText.DecodeByteStrings("[0x10, -1.5e2, 007, Infinity, -inf, 1E2]"u8).Value!.AsArray();

        Assert.Equal([16, -150, 7, double.PositiveInfinity, double.NegativeInfinity, 100], values.Select(static value => value!.GetValue<double>()));
        Assert.True(double.IsNaN(CjsonText.DecodeByteStrings("nan"u8).Value!.GetValue<double>()));
    }

    [Fact]
    public void Keeps_nulls_and_the_last_duplicate_key()
    {
        var table = CjsonText.DecodeByteStrings("""{"a":1,"a":2,"b":null, "c" : [true,false,null]}"""u8).Value!.AsObject();

        Assert.Equal(2, table["a"]!.GetValue<double>());
        Assert.True(table.ContainsKey("b"));
        Assert.Null(table["b"]);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("[true,false,null]"), table["c"]));
    }
}
