using WoodRun.Declarative.Loading;
using WoodRun.Schema;

namespace WoodRun.Declarative.Tests.ProcessAutoFields;

internal static class SelectProcessing
{
    private const string WorkspaceField = "_workspace";

    private const string Service = """
        {"protocol":"http","port":80,"connect_timeout":60000,"read_timeout":60000,"write_timeout":60000,"retries":5,"enabled":true}
        """;

    private const string Route = """
        {"preserve_host":false,"regex_priority":0,"strip_path":true,"protocols":["http","https"],
         "https_redirect_status_code":426,"request_buffering":true,"response_buffering":true}
        """;

    public static JsonObject ServiceWith(string overrides) => Merge(Service, overrides);

    public static JsonObject RouteWith(string overrides) => Merge(Route, overrides);

    public static void Same(DeclarativeConfigLoader loader, string yaml, JsonObject expected)
    {
        var processed = loader.Schema.ProcessAutoFields(WithLyamlNulls(DeclarativeTestKit.Yaml(yaml)).AsObject(), ProcessContext.Select, new ProcessOptions { Nulls = false });
        Assert.NotNull(processed.Data);
        Assert.Equal("default", processed.Data[WorkspaceField]?.GetValue<string>());
        processed.Data.Remove(WorkspaceField);
        DeclarativeTestKit.SameJson(expected.ToJsonString(), processed.Data);
    }

    public static JsonObject Config(params (string Key, JsonNode Value)[] entries)
    {
        var config = new JsonObject { ["_format_version"] = "1.1", ["_transform"] = true };
        foreach (var (key, value) in entries)
        {
            config[key] = value;
        }

        return config;
    }

    private static JsonNode WithLyamlNulls(JsonNode? node) => node switch
    {
        null => new JsonObject(),
        JsonObject table => new JsonObject(table.Select(static property => KeyValuePair.Create(property.Key, (JsonNode?)WithLyamlNulls(property.Value)))),
        JsonArray array => new JsonArray([.. array.Select(static item => (JsonNode?)WithLyamlNulls(item))]),
        _ => node.DeepClone(),
    };

    private static JsonObject Merge(string defaults, string overrides)
    {
        var result = JsonNode.Parse(defaults)!.AsObject();
        foreach (var (key, value) in JsonNode.Parse(overrides)!.AsObject())
        {
            result[key] = value?.DeepClone();
        }

        return result;
    }
}
