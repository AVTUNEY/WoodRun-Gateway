using WoodRun.Schema.Definitions;

namespace WoodRun.Pdk.Plugins;

public readonly record struct PluginScopes(bool NoRoute, bool NoService, bool NoConsumer)
{
    private const string RouteField = "route";
    private const string ServiceField = "service";
    private const string ConsumerField = "consumer";

    public static PluginScopes From(SchemaDefinition schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        return new PluginScopes(
            HasNullOnly(schema, RouteField),
            HasNullOnly(schema, ServiceField),
            HasNullOnly(schema, ConsumerField));
    }

    private static bool HasNullOnly(SchemaDefinition schema, string name) =>
        schema.Fields.Any(field => field.Name == name && field.Eq is { IsNull: true });
}
