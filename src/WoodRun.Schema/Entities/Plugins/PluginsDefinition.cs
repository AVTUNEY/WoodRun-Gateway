using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Plugins;

internal static class PluginsDefinition
{
    public const string Name = "plugins";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        CacheKey = ["name", "route", "service", "consumer"],
        Workspaceable = true,
        EndpointKey = "instance_name",
        SubschemaKey = "name",
        SubschemaError = "plugin '%s' not enabled; add it to the 'plugins' configuration property",
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            new FieldDefinition { Name = "name", Type = FieldType.String, Required = true, Description = "The name of the Plugin that's going to be added." },
            CommonTypedefs.Utf8Name with { Name = "instance_name" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            Scope("route", "routes", "If set, the plugin will only activate when receiving requests via the specified route."),
            Scope("service", "services", "If set, the plugin will only activate when receiving requests via one of the routes belonging to the specified service. "),
            Scope("consumer", "consumers", "If set, the plugin will activate only for requests where the specified has been authenticated."),
            new FieldDefinition { Name = "config", Type = FieldType.Record, Abstract = true, Description = "The configuration properties for the Plugin." },
            CommonTypedefs.Protocols with { Name = "protocols" },
            new FieldDefinition { Name = "enabled", Type = FieldType.Boolean, Required = true, Default = true, Description = "Whether the plugin is applied." },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
    };

    private static FieldDefinition Scope(string name, string reference, string description) => new()
    {
        Name = name,
        Type = FieldType.Foreign,
        Reference = reference,
        Default = Literal.Null,
        OnDelete = "cascade",
        Description = description,
    };
}
