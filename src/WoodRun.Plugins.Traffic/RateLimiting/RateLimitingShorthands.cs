using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal static class RateLimitingShorthands
{
    public static IReadOnlyList<ShorthandField> All { get; } = For("rate-limiting");

    public static IReadOnlyList<ShorthandField> For(string plugin) =>
    [
        Redis(plugin, "redis_host", "host", FieldType.String),
        Redis(plugin, "redis_port", "port", FieldType.Integer),
        Redis(plugin, "redis_password", "password", FieldType.String, lenMin: 0),
        Redis(plugin, "redis_username", "username", FieldType.String),
        Redis(plugin, "redis_ssl", "ssl", FieldType.Boolean),
        Redis(plugin, "redis_ssl_verify", "ssl_verify", FieldType.Boolean),
        Redis(plugin, "redis_server_name", "server_name", FieldType.String),
        Redis(plugin, "redis_timeout", "timeout", FieldType.Integer),
        Redis(plugin, "redis_database", "database", FieldType.Integer),
    ];

    private static ShorthandField Redis(string plugin, string name, string target, FieldType type, int? lenMin = null) => new()
    {
        Field = new FieldDefinition
        {
            Name = name,
            Type = type,
            LenMin = lenMin,
            Deprecation = new Deprecation
            {
                Message = $"{plugin}: config.{name} is deprecated, please use config.redis.{target} instead",
                RemovalInVersion = "4.0",
                ReplacedWith = [new ReplacedWith(["redis", target])],
            },
        },
        Expand = value => new JsonObject { ["redis"] = new JsonObject { [target] = value?.DeepClone() } },
        TranslateBackwards = ["redis", target],
    };
}
