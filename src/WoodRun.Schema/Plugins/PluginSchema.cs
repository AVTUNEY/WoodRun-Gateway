using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Plugins;

public sealed record PluginSchema(string Name, SchemaDefinition Config, IReadOnlyList<SchemaDefinition> Entities);
