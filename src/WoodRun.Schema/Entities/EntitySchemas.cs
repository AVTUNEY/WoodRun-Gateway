namespace WoodRun.Schema.Entities;

public static class EntitySchemas
{
    public static IReadOnlyList<string> CoreEntityNames { get; } =
    [
        "workspaces",
        "consumers",
        "certificates",
        "services",
        "routes",
        "snis",
        "upstreams",
        "targets",
        "plugins",
        "tags",
        "ca_certificates",
        "clustering_data_planes",
        "parameters",
        "vaults",
        "key_sets",
        "keys",
        "filter_chains",
    ];

    public static SchemaRegistry Build(EntitySchemaOptions? options = null)
    {
        options ??= EntitySchemaOptions.Default;
        var registry = new SchemaRegistry(options.Environment);
        foreach (var registration in EntityDefinitions.Create(options))
        {
            var schema = Require(EntityFactory.Create(registration.Definition, registry), registration.Definition.Name);
            foreach (var (key, subschema) in registration.Subschemas)
            {
                var error = EntityFactory.NewSubschema(schema, key, subschema);
                if (error is not null)
                {
                    throw new InvalidOperationException(error);
                }
            }
        }

        registry.PluginEntityNames = [.. options.Plugins.Plugins.SelectMany(static plugin => plugin.Entities).Select(static entity => entity.Name!)];
        return registry;
    }

    private static EntitySchema Require(SchemaBuildResult result, string? name) =>
        result.Schema ?? throw new InvalidOperationException($"{name}: {result.Error}");
}
