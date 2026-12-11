using WoodRun.Declarative.Errors;
using WoodRun.Declarative.Loading;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Tests;

internal static class DeclarativeTestKit
{
    public static DeclarativeConfigLoader CreateLoader() => new();

    public static DeclarativeConfigLoader CreateBundledLoader() => new(new DeclarativeLoaderOptions
    {
        Schemas = new WoodRun.Schema.Entities.EntitySchemaOptions { Plugins = WoodRun.Host.Hosting.GatewayPlugins.Bundled.Schemas },
    });

    public static JsonObject Yaml(string text)
    {
        var result = DeclarativeConfigLoader.Unserialize(text, "test.yml");
        Assert.True(result.IsValid, result.Error);
        return result.Config!;
    }

    public static JsonObject Json(string text) => JsonNode.Parse(text)!.AsObject();

    public static void Valid(ValidationResult result) => Assert.True(result.IsValid, result.Errors?.ToString());

    public static void Errors(string expectedJson, ErrorTree? actual)
    {
        Assert.NotNull(actual);
        var expected = JsonNode.Parse(expectedJson);
        var json = actual.ToJson();
        Assert.True(JsonNode.DeepEquals(expected, json), $"expected {expected!.ToJsonString()} but got {json.ToJsonString()}");
    }

    public static void Message(string expected, ErrorTree actual) =>
        Assert.Equal("declarative config is invalid: " + expected, DeclarativeError.Create(actual).Message);

    public static void SameJson(string expectedJson, JsonNode? actual)
    {
        var expected = JsonNode.Parse(expectedJson);
        Assert.True(JsonNode.DeepEquals(expected, actual), $"expected {expected!.ToJsonString()} but got {actual?.ToJsonString()}");
    }
}
