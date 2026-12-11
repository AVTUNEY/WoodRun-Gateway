using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.ProxyCache;

internal static class ProxyCacheSchema
{
    public const string Name = "proxy-cache";
    public const string DefaultDictionary = "woodrun_db_cache";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.Protocols with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition { Name = "response_code", Type = FieldType.Array, Default = Literal.Json("[200,301,404]"), Elements = new FieldDefinition { Type = FieldType.Integer, Between = new NumberRange(100, 900) }, LenMin = 1, Required = true, Description = "Upstream response status code considered cacheable." },
                    new FieldDefinition { Name = "request_method", Type = FieldType.Array, Default = Literal.Json("""["GET","HEAD"]"""), Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["HEAD", "GET", "POST", "PATCH", "PUT"] }, Required = true, Description = "Downstream request methods considered cacheable." },
                    new FieldDefinition { Name = "content_type", Type = FieldType.Array, Default = Literal.Json("""["text/plain","application/json"]"""), Elements = new FieldDefinition { Type = FieldType.String }, Required = true, Description = "Upstream response content types considered cacheable. The plugin performs an **exact match** against each specified value." },
                    new FieldDefinition { Name = "cache_ttl", Type = FieldType.Integer, Default = 300, Gt = 0, Description = "TTL, in seconds, of cache entities." },
                    new FieldDefinition { Name = "strategy", Type = FieldType.String, OneOf = ["memory"], Required = true, Description = "The backing data store in which to hold cache entities." },
                    new FieldDefinition { Name = "cache_control", Type = FieldType.Boolean, Default = false, Required = true, Description = "When enabled, respect the Cache-Control behaviors defined in RFC7234." },
                    new FieldDefinition { Name = "ignore_uri_case", Type = FieldType.Boolean, Required = false, Default = false },
                    new FieldDefinition { Name = "storage_ttl", Type = FieldType.Integer, Description = "Number of seconds to keep resources in the storage backend. This value is independent of `cache_ttl` or resource TTLs defined by Cache-Control behaviors." },
                    new FieldDefinition
                    {
                        Name = "memory",
                        Type = FieldType.Record,
                        Fields = [new FieldDefinition { Name = "dictionary_name", Type = FieldType.String, Required = true, Default = DefaultDictionary, Description = "The name of the shared dictionary in which to hold cache entities when the memory strategy is selected." }],
                    },
                    Strings("vary_query_params", "Relevant query parameters considered for the cache key. If undefined, all params are taken into consideration."),
                    Strings("vary_headers", "Relevant headers considered for the cache key. If undefined, none of the headers are taken into consideration."),
                    new FieldDefinition
                    {
                        Name = "response_headers",
                        Type = FieldType.Record,
                        Description = "Caching related diagnostic headers that should be included in cached responses",
                        Fields =
                        [
                            new FieldDefinition { Name = "age", Type = FieldType.Boolean, Default = true },
                            new FieldDefinition { Name = "X-Cache-Status", Type = FieldType.Boolean, Default = true },
                            new FieldDefinition { Name = "X-Cache-Key", Type = FieldType.Boolean, Default = true },
                        ],
                    },
                ],
            },
        ],
        EntityChecks = [new CustomEntityCheck(["config"], CheckDictionary)],
    };

    private static FieldDefinition Strings(string name, string description) =>
        new() { Name = name, Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.String }, Description = description };

    private static CheckResult CheckDictionary(JsonObject entity)
    {
        var config = entity["config"];
        var name = config?["memory"]?["dictionary_name"]?.GetValue<string>();
        return config?["strategy"]?.GetValue<string>() != "memory" || name == DefaultDictionary
            ? CheckResult.Ok
            : CheckResult.Fail($"missing shared dict '{name}'");
    }
}
