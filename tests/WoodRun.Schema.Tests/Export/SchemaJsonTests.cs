using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Entities;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Export;

namespace WoodRun.Schema.Tests.Export;

public sealed class SchemaJsonTests
{
    [Fact]
    public void Renders_fields_as_name_keyed_objects_in_declaration_order()
    {
        var json = SchemaJson.Render(EntitySchemas.Build().Get("services")!.Definition);

        var names = json["fields"]!.AsArray().Select(static field => field!.AsObject().Single().Key).ToList();
        Assert.Equal(["id", "created_at", "updated_at", "name", "retries", "protocol", "host", "port", "path"], names.Take(9));
        Assert.Equal("""{"type":"integer","default":5,"description":"The number of retries to execute upon failure to proxy.","between":[0,32767]}""", Field(json, "retries").ToJsonString());
        Assert.Equal("protocol", json["entity_checks"]![0]!["conditional"]!["if_field"]!.GetValue<string>());
    }

    [Fact]
    public void Keeps_explicit_false_flags_and_schema_attribute_names()
    {
        var definition = new SchemaDefinition
        {
            Fields =
            [
                new FieldDefinition { Name = "realm", Type = FieldType.String, Required = false },
                new FieldDefinition { Name = "kid", Type = FieldType.String, Unique = false },
                new FieldDefinition { Name = "name", Type = FieldType.String, UniqueAcrossWorkspaces = true },
                new FieldDefinition { Name = "options", Type = FieldType.Map, Default = Literal.Json("{}") },
                new FieldDefinition { Name = "ratio", Type = FieldType.Number, Between = new NumberRange(0, double.PositiveInfinity) },
            ],
            EntityChecks = [new MutuallyRequiredCheck(["realm", "kid"]), new CustomEntityCheck(["name"], static _ => CheckResult.Ok) { RunWithMissingFields = true }],
        };

        var json = SchemaJson.Render(definition);

        Assert.Equal("""{"type":"string","required":false}""", Field(json, "realm").ToJsonString());
        Assert.Equal("""{"type":"string","unique":false}""", Field(json, "kid").ToJsonString());
        Assert.Equal("""{"type":"string","unique_across_ws":true}""", Field(json, "name").ToJsonString());
        Assert.Equal("""{"type":"map","default":[]}""", Field(json, "options").ToJsonString());
        Assert.Equal("""[0,"inf"]""", Field(json, "ratio")["between"]!.ToJsonString());
        Assert.Equal("""[{"mutually_required":["realm","kid"]},{"custom_entity_check":{"field_sources":["name"],"run_with_missing_fields":true}}]""", json["entity_checks"]!.ToJsonString());
    }

    [Fact]
    public void Renders_conditional_checks_with_partial_field_tables()
    {
        var routes = SchemaJson.Render(EntitySchemas.Build().Get("routes")!.Definition);

        var conditional = routes["entity_checks"]!.AsArray().First(static check => check!.AsObject().ContainsKey("conditional"))!["conditional"]!;
        Assert.Equal("protocols", conditional["if_field"]!.GetValue<string>());
        Assert.False(conditional["if_match"]!.AsObject().ContainsKey("type"));
        Assert.Equal("""{"len_eq":0}""", conditional["then_match"]!.ToJsonString());
    }

    private static JsonObject Field(JsonObject schema, string name) =>
        schema["fields"]!.AsArray().Select(static field => field!.AsObject()).First(field => field.ContainsKey(name))[name]!.AsObject();
}
