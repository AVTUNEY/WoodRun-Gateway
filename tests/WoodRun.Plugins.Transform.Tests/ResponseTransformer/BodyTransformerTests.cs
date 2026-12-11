using System.Text.Json.Nodes;
using WoodRun.Plugins.Transform.ResponseTransformer;

namespace WoodRun.Plugins.Transform.Tests.ResponseTransformer;

public sealed class BodyTransformerTests
{
    private static readonly ResponseTransformerConfig _add = new()
    {
        Add = new() { Json = ["p1:v1", "p3:value:3", "p4:\"v1\"", "p5:-1", "p6:false", "p7:true"], JsonTypes = ["string", "string", "string", "number", "boolean", "boolean"] },
    };

    private static readonly ResponseTransformerConfig _append = new()
    {
        Append = new() { Json = ["p1:v1", "p3:\"v1\"", "p4:-1", "p5:false", "p6:true"], JsonTypes = ["string", "string", "number", "boolean", "boolean"] },
    };

    [Theory(DisplayName = "transform_json_body() add")]
    [InlineData("""{"p2":"v1"}""", """{"p1":"v1","p2":"v1","p3":"value:3","p4":"\"v1\"","p5":-1,"p6":false,"p7":true}""")]
    [InlineData("""{"p2":-1}""", """{"p1":"v1","p2":-1,"p3":"value:3","p4":"\"v1\"","p5":-1,"p6":false,"p7":true}""")]
    [InlineData("""{"p2":false}""", """{"p1":"v1","p2":false,"p3":"value:3","p4":"\"v1\"","p5":-1,"p6":false,"p7":true}""")]
    [InlineData("""{"p2":"v1","a":[]}""", """{"p1":"v1","p2":"v1","p3":"value:3","p4":"\"v1\"","p5":-1,"p6":false,"p7":true,"a":[]}""")]
    public void Adds(string body, string expected) => Same(expected, ResponseJson.Transform(_add, body));

    [Theory(DisplayName = "transform_json_body() append")]
    [InlineData("""{"p2":"v1"}""", """{"p2":"v1","p1":["v1"],"p3":["\"v1\""],"p4":[-1],"p5":[false],"p6":[true]}""")]
    [InlineData("""{"p1":"v2"}""", """{"p1":["v2","v1"],"p3":["\"v1\""],"p4":[-1],"p5":[false],"p6":[true]}""")]
    [InlineData("""{"p4":"v2"}""", """{"p1":["v1"],"p3":["\"v1\""],"p4":["v2",-1],"p5":[false],"p6":[true]}""")]
    [InlineData("""{"p5":"v5","p6":"v6"}""", """{"p1":["v1"],"p3":["\"v1\""],"p4":[-1],"p5":["v5",false],"p6":["v6",true]}""")]
    public void Appends(string body, string expected) => Same(expected, ResponseJson.Transform(_append, body));

    [Fact(DisplayName = "transform_json_body() remove, rename, replace")]
    public void Removes_renames_and_replaces()
    {
        var config = new ResponseTransformerConfig
        {
            Remove = new() { Json = ["p1"] },
            Rename = new() { Json = ["p2:p3"] },
            Replace = new() { Json = ["p4:v4", "p9:never"] },
        };

        Same("""{"p3":"v2","p4":"v4","a":[]}""", ResponseJson.Transform(config, """{"p1":"v1","p2":"v2","p4":"x","a":[]}"""));
    }

    [Fact(DisplayName = "transform_json_body() keeps empty arrays as arrays")]
    public void Encodes_empty_arrays() =>
        Assert.Contains("\"a\":[]", ResponseJson.Transform(_add, """{"a":[]}"""), StringComparison.Ordinal);

    [Fact(DisplayName = "gracefully fails transforming invalid json body")]
    public void Ignores_invalid_json() => Assert.Null(ResponseJson.Transform(_add, "{oops"));

    [Theory]
    [InlineData("application/json", true)]
    [InlineData("application/json; charset=utf-8", true)]
    [InlineData("application/problem+json", true)]
    [InlineData("text/plain, application/json", true)]
    [InlineData("text/json", false)]
    [InlineData("application/json; bad", false)]
    [InlineData(null, false)]
    public void Detects_json_media_types(string? contentType, bool expected) =>
        Assert.Equal(expected, JsonMediaType.IsJson(contentType));

    private static void Same(string expected, string? actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual!)), actual);
}
