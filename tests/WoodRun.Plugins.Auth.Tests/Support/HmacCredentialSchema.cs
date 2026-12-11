using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.HmacAuth;
using WoodRun.Schema;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Plugins;

namespace WoodRun.Plugins.Auth.Tests.Support;

internal static class HmacCredentialSchema
{
    public const string ConsumerId = "e0000000-0000-4000-8000-000000000001";

    private static readonly EntitySchema _schema = Build();

    public static JsonObject WithConsumer(string json)
    {
        var entity = JsonNode.Parse(json)!.AsObject();
        entity["consumer"] = new JsonObject { ["id"] = ConsumerId };
        return entity;
    }

    public static ProcessResult Process(JsonObject entity, ProcessContext context) => _schema.ProcessAutoFields(entity, context);

    public static ErrorTree? Insert(JsonObject entity) => Validate(entity, ProcessContext.Insert);

    public static ErrorTree? Upsert(JsonObject entity) => Validate(entity, ProcessContext.Upsert);

    public static ErrorTree? Update(JsonObject entity)
    {
        var processed = _schema.ProcessAutoFields(entity, ProcessContext.Update);
        return processed.Errors ?? _schema.ValidateUpdate(processed.Data!).Errors;
    }

    private static ErrorTree? Validate(JsonObject entity, ProcessContext context)
    {
        var processed = _schema.ProcessAutoFields(entity, context);
        if (processed.Errors is { } errors)
        {
            return errors;
        }

        return context == ProcessContext.Upsert ? _schema.ValidateUpsert(processed.Data!).Errors : _schema.ValidateInsert(processed.Data!).Errors;
    }

    private static EntitySchema Build()
    {
        var definition = new HmacAuthDefinition();
        var registry = EntitySchemas.Build(new EntitySchemaOptions
        {
            Plugins = new PluginSchemaSet([new PluginSchema(definition.Name, definition.Schema, definition.Entities)]),
        });
        return registry.Get("hmacauth_credentials")!;
    }
}
