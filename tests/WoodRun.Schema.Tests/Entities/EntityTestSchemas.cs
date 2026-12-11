using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Router.Validation;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.Routes;
using WoodRun.Schema.Entities.Services;

namespace WoodRun.Schema.Tests.Entities;

internal static class EntityTestSchemas
{
    public static EntitySchema Plain(SchemaRegistry registry, SchemaDefinition definition) => EntitySchema.Create(definition, registry);

    public static EntitySchema Entity(SchemaRegistry registry, SchemaDefinition definition)
    {
        var result = EntityFactory.Create(definition, registry);
        Assert.True(result.IsValid, result.Error);
        return result.Schema!;
    }

    public static EntitySchema Routes(RouterFlavor flavor, IRouteSyntaxValidator? syntax = null)
    {
        var registry = new SchemaRegistry();
        Plain(registry, CertificatesDefinition.Definition);
        Plain(registry, ServicesDefinition.Definition);
        syntax ??= new AtcRouteSyntaxValidator(DotNetRouteSyntaxValidator.Instance);
        var routes = Entity(registry, RoutesDefinition.Create(flavor, syntax));
        foreach (var (key, subschema) in RouteSubschemas.Create(flavor, syntax))
        {
            Assert.Null(EntityFactory.NewSubschema(routes, key, subschema));
        }

        return routes;
    }

    public static JsonObject Insert(EntitySchema schema, string json) => Insert(schema, TestJson.Object(json));

    public static JsonObject Insert(EntitySchema schema, JsonObject input)
    {
        var processed = schema.ProcessAutoFields(input, ProcessContext.Insert);
        Assert.True(processed.IsValid, processed.Errors?.ToString());
        return processed.Data!;
    }

    public static ValidationResult InsertAndValidate(EntitySchema schema, string json) => schema.Validate(Insert(schema, json));

    public static string? Message(ValidationResult result, params object[] path)
    {
        ErrorValue? current = result.Errors;
        foreach (var key in path)
        {
            current = (current as ErrorTree)?[key is int index ? ErrorKey.At(index) : ErrorKey.Of((string)key)];
        }

        return (current as ErrorMessage)?.Text;
    }
}
