using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeRedisShorthands
{
    public static IReadOnlyList<ShorthandField> All { get; } =
    [
        Legacy("auth", FieldType.String, ["password"], 0),
        Legacy("ssl_server_name", FieldType.String, ["server_name"], null),
        Legacy("namespace", FieldType.String, ["extra_options", "namespace"], 0),
        Legacy("scan_count", FieldType.Integer, ["extra_options", "scan_count"], null),
    ];

    private static ShorthandField Legacy(string name, FieldType type, IReadOnlyList<string> target, int? lenMin) => new()
    {
        Field = new FieldDefinition
        {
            Name = name,
            Type = type,
            LenMin = lenMin,
            Deprecation = new Deprecation
            {
                Message = $"acme: config.storage_config.redis.{name} is deprecated, please use config.storage_config.redis.{string.Join('.', target)} instead",
                RemovalInVersion = "4.0",
                ReplacedWith = [new ReplacedWith(target)],
            },
        },
        Expand = value => Nest(target, value),
        TranslateBackwards = target,
    };

    private static JsonObject Nest(IReadOnlyList<string> path, JsonNode? value)
    {
        var node = value?.DeepClone();
        for (var index = path.Count - 1; index >= 0; index--)
        {
            node = new JsonObject { [path[index]] = node };
        }

        return (JsonObject)node!;
    }
}
