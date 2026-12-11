using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Typedefs;

public static class PluginTypedefs
{
    public const string LuaCodeUnsupported = "Lua code is not supported";

    public static FieldDefinition Queue { get; } = new()
    {
        Type = FieldType.Record,
        Fields =
        [
            new FieldDefinition { Name = "max_batch_size", Type = FieldType.Integer, Default = 1, Between = new NumberRange(1, 1000000), Description = "Maximum number of entries that can be processed at a time." },
            new FieldDefinition { Name = "max_coalescing_delay", Type = FieldType.Number, Default = 1, Between = new NumberRange(0, 3600), Description = "Maximum number of (fractional) seconds to elapse after the first entry was queued before the queue starts calling the handler." },
            new FieldDefinition { Name = "max_entries", Type = FieldType.Integer, Default = 10000, Between = new NumberRange(1, 1000000), Description = "Maximum number of entries that can be waiting on the queue." },
            new FieldDefinition { Name = "max_bytes", Type = FieldType.Integer, Description = "Maximum number of bytes that can be waiting on a queue, requires string content." },
            new FieldDefinition { Name = "max_retry_time", Type = FieldType.Number, Default = 60, Description = "Time in seconds before the queue gives up calling a failed handler for a batch." },
            new FieldDefinition { Name = "initial_retry_delay", Type = FieldType.Number, Default = 0.01, Between = new NumberRange(0.001, 1000000), Description = "Time in seconds before the initial retry is made for a failing batch." },
            new FieldDefinition { Name = "max_retry_delay", Type = FieldType.Number, Default = 60, Between = new NumberRange(0.001, 1000000), Description = "Maximum time in seconds between retries, caps exponential backoff." },
            new FieldDefinition { Name = "concurrency_limit", Type = FieldType.Integer, Default = 1, OneOf = [-1, 1], Description = "The number of of queue delivery timers. -1 indicates unlimited." },
        ],
    };

    public static FieldDefinition Redis { get; } = new()
    {
        Type = FieldType.Record,
        Description = "Redis configuration",
        Fields =
        [
            NetworkTypedefs.Host with { Name = "host" },
            CommonTypedefs.Port with { Name = "port", Default = 6379 },
            CommonTypedefs.Timeout with { Name = "timeout", Default = 2000 },
            new FieldDefinition { Name = "username", Type = FieldType.String, Referenceable = true, Description = "Username to use for Redis connections. If undefined, ACL authentication won't be performed. This requires Redis v6.0.0+. To be compatible with Redis v5.x.y, you can set it to `default`." },
            new FieldDefinition { Name = "password", Type = FieldType.String, Encrypted = true, Referenceable = true, LenMin = 0, Description = "Password to use for Redis connections. If undefined, no AUTH commands are sent to Redis." },
            new FieldDefinition { Name = "database", Type = FieldType.Integer, Default = 0, Description = "Database to use for the Redis connection when using the `redis` strategy" },
            new FieldDefinition { Name = "ssl", Type = FieldType.Boolean, Required = false, Default = false, Description = "If set to true, uses SSL to connect to Redis." },
            new FieldDefinition { Name = "ssl_verify", Type = FieldType.Boolean, Required = false, Default = false, Description = "If set to true, verifies the validity of the server SSL certificate. If setting this parameter, also configure `lua_ssl_trusted_certificate` in `woodrun.conf` to specify the CA (or server) certificate used by your Redis server. You may also need to configure `lua_ssl_verify_depth` accordingly." },
            NetworkTypedefs.Sni with { Name = "server_name", Required = false },
        ],
    };

    public static FieldDefinition LuaCode { get; } = new()
    {
        Type = FieldType.Map,
        Keys = new FieldDefinition { Type = FieldType.String, LenMin = 1 },
        Values = new FieldDefinition { Type = FieldType.String, LenMin = 1, CustomValidator = static _ => CheckResult.Fail(LuaCodeUnsupported) },
        Description = "Lua code as a key-value map",
    };
}
