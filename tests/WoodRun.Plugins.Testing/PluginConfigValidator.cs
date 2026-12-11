using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Plugins;

namespace WoodRun.Plugins.Testing;

public static class PluginConfigValidator
{
    public static PluginValidation Validate(IPluginDefinition definition, string config, string? extraFields = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var registry = EntitySchemas.Build(new EntitySchemaOptions
        {
            Plugins = new PluginSchemaSet([new PluginSchema(definition.Name, definition.Schema, definition.Entities)]),
        });
        var plugins = registry.Get("plugins")!;
        var entity = extraFields is null ? [] : JsonNode.Parse(extraFields)!.AsObject();
        entity["id"] = Guid.NewGuid().ToString();
        entity["name"] = definition.Name;
        entity["config"] = JsonNode.Parse(config);
        var processed = plugins.ProcessAutoFields(entity, ProcessContext.Insert);
        if (processed.Errors is { } processErrors)
        {
            return new PluginValidation(null, processErrors);
        }

        var result = plugins.ValidateInsert(processed.Data!);
        return new PluginValidation(result.IsValid ? processed.Data : null, result.Errors);
    }
}
