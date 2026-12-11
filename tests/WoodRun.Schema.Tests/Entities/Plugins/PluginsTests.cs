using WoodRun.Core;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.Consumers;
using WoodRun.Schema.Entities.Plugins;
using WoodRun.Schema.Entities.Routes;
using WoodRun.Schema.Entities.Services;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Tests.Entities.Plugins;

public sealed class PluginsTests
{
    private const string NeedsPluginSchemas = "needs the bundled plugin config schemas (Phase 3)";

    private readonly EntitySchema _plugins = CreatePlugins();

    [Fact(DisplayName = "has a cache_key")]
    public void Has_a_cache_key() => Assert.NotNull(_plugins.Definition.CacheKey);

    [Fact(DisplayName = "should not validate if the plugin doesn't exist (not installed)")]
    public void Should_not_validate_if_the_plugin_does_not_exist()
    {
        var result = _plugins.Validate(EntityTestSchemas.Insert(_plugins, """{"name": "world domination"}"""));

        ErrorAssert.Invalid(result);
        Assert.Equal("plugin 'world domination' not enabled; add it to the 'plugins' configuration property", result.Errors!.GetMessage("name"));
    }

    [Fact(DisplayName = "should validate a plugin configuration's `config` field", Skip = NeedsPluginSchemas)]
    public void Should_validate_a_plugin_configurations_config_field()
    {
    }

    [Fact(DisplayName = "should produce a base config if none is specified and the config field does not have a top-level default", Skip = NeedsPluginSchemas)]
    public void Should_produce_a_base_config_if_none_is_specified()
    {
    }

    [Fact(DisplayName = "should be valid if no value is specified for a subfield and if the config schema has default as empty array", Skip = NeedsPluginSchemas)]
    public void Should_be_valid_if_no_value_is_specified_for_a_subfield()
    {
    }

    [Fact(DisplayName = "no_route")]
    public void No_route() => AssertScopeRefused("with-no-route", "route", CommonTypedefs.NoRoute);

    [Fact(DisplayName = "no_service")]
    public void No_service() => AssertScopeRefused("with-no-service", "service", CommonTypedefs.NoService);

    [Fact(DisplayName = "no_consumer")]
    public void No_consumer() => AssertScopeRefused("with-no-consumer", "consumer", CommonTypedefs.NoConsumer);

    [Fact(DisplayName = "accepts a plugin if configured for route", Skip = NeedsPluginSchemas)]
    public void Accepts_a_plugin_if_configured_for_route()
    {
    }

    [Fact(DisplayName = "accepts a plugin if configured for service", Skip = NeedsPluginSchemas)]
    public void Accepts_a_plugin_if_configured_for_service()
    {
    }

    [Fact(DisplayName = "accepts a plugin if configured for consumer", Skip = NeedsPluginSchemas)]
    public void Accepts_a_plugin_if_configured_for_consumer()
    {
    }

    [Fact(DisplayName = "ensure every bundled plugin schema must have protocols field", Skip = NeedsPluginSchemas)]
    public void Ensure_every_bundled_plugin_schema_must_have_protocols_field()
    {
    }

    private void AssertScopeRefused(string name, string scope, FieldDefinition typedef)
    {
        var subschema = new SchemaDefinition
        {
            Name = name,
            Fields =
            [
                typedef with { Name = scope },
                new FieldDefinition
                {
                    Name = "config",
                    Type = FieldType.Record,
                    Fields = [new FieldDefinition { Name = "string", Type = FieldType.String, Required = true }],
                },
            ],
        };
        Assert.Null(EntityFactory.NewSubschema(_plugins, name, subschema));

        var refused = Plugin(name, new JsonObject { ["id"] = Guid.NewGuid().ToString() });
        ErrorAssert.Equal(new JsonObject { [scope] = "value must be null" }.ToJsonString(), _plugins.Validate(EntityTestSchemas.Insert(_plugins, refused)));

        var accepted = Plugin(name, null);
        ErrorAssert.Valid(_plugins.Validate(EntityTestSchemas.Insert(_plugins, accepted)));

        JsonObject Plugin(string pluginName, JsonNode? scopeValue) => new()
        {
            ["name"] = pluginName,
            [scope] = scopeValue,
            ["config"] = new JsonObject { ["string"] = "foo" },
        };
    }

    private static EntitySchema CreatePlugins()
    {
        var registry = new SchemaRegistry();
        EntityTestSchemas.Entity(registry, ConsumersDefinition.Definition);
        EntityTestSchemas.Entity(registry, CertificatesDefinition.Definition);
        EntityTestSchemas.Entity(registry, ServicesDefinition.Definition);
        EntityTestSchemas.Entity(registry, RoutesDefinition.Create(RouterFlavor.TraditionalCompatible, DotNetRouteSyntaxValidator.Instance));
        return EntityTestSchemas.Entity(registry, PluginsDefinition.Definition);
    }
}
