using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Testing;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Logging.Tests.Support;

internal static class LuaCustomFields
{
    public const string NewValues = """
        {"new_field":"return 123","nested.keys":"return 456","escape\\.dots":"return 789","nested.escape\\.dots":"return 135"}
        """;

    public const string UnsetRoute = """{"route":"return nil"}""";

    public static void AssertRejected(IPluginDefinition definition, string config, string customFields)
    {
        var withFields = JsonNode.Parse(config)!.AsObject();
        withFields["custom_fields_by_lua"] = JsonNode.Parse(customFields);

        var validation = PluginConfigValidator.Validate(definition, withFields.ToJsonString());

        Assert.False(validation.IsValid);
        Assert.Equal(PluginTypedefs.LuaCodeUnsupported, validation.ConfigError("custom_fields_by_lua")!.GetValue<string>());
    }
}
