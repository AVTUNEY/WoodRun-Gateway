using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.AiPromptGuard;
using WoodRun.Plugins.Ai.Tests.Support;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Ai.Tests.AiPromptGuard;

public sealed class AiPromptGuardSchemaTests
{
    private const string AtLeastOne = "at least one of these fields must be non-empty: 'config.allow_patterns', 'config.deny_patterns'";

    private static readonly AiPromptGuardDefinition _definition = new(PluginServices.Default);

    [Fact(DisplayName = "ai-prompt-guard: (schema) won't allow both allow_patterns and deny_patterns to be unset")]
    public void Rejects_missing_patterns()
    {
        var result = Validate("""{"allow_all_conversation_history":true}""");

        Assert.False(result.IsValid);
        Assert.Equal(AtLeastOne, result.Errors?.ToJson()["@entity"]?[0]?.GetValue<string>());
    }

    [Fact(DisplayName = "ai-prompt-guard: (schema) won't allow both allow_patterns and deny_patterns to be empty arrays")]
    public void Rejects_empty_patterns()
    {
        var result = Validate("""{"allow_all_conversation_history":true,"allow_patterns":[],"deny_patterns":[]}""");

        Assert.False(result.IsValid);
        Assert.Equal(AtLeastOne, result.Errors?.ToJson()["@entity"]?[0]?.GetValue<string>());
    }

    [Fact(DisplayName = "ai-prompt-guard: (schema) won't allow patterns that are too long")]
    public void Rejects_long_patterns()
    {
        var result = Validate(string.Concat("""{"allow_all_conversation_history":true,"allow_patterns":[""", "\"", new string('x', 501), "\"]}"));

        Assert.False(result.IsValid);
        AiJson.Same(JsonNode.Parse("""{"config":{"allow_patterns":["length must be at most 500"]}}"""), result.Errors!.ToJson());
    }

    [Fact(DisplayName = "ai-prompt-guard: (schema) won't allow too many array items")]
    public void Rejects_too_many_patterns()
    {
        var result = Validate("""{"allow_all_conversation_history":true,"allow_patterns":["pattern","pattern","pattern","pattern","pattern","pattern","pattern","pattern","pattern","pattern","pattern"]}""");

        Assert.False(result.IsValid);
        AiJson.Same(JsonNode.Parse("""{"config":{"allow_patterns":"length must be at most 10"}}"""), result.Errors!.ToJson());
    }

    [Fact(DisplayName = "ai-prompt-guard: (schema) allow_all_conversation_history needs to be false if match_all_roles is set to true")]
    public void Requires_history_check_for_all_roles()
    {
        var result = Validate("""{"allow_patterns":["wat"],"allow_all_conversation_history":true,"match_all_roles":true}""");

        Assert.False(result.IsValid);
        AiJson.Same(
            JsonNode.Parse("""{"@entity":["failed conditional validation given value of field 'config.match_all_roles'"],"config":{"allow_all_conversation_history":"value must be false"}}"""),
            result.Errors!.ToJson());
    }

    private static PluginValidation Validate(string config) => PluginConfigValidator.Validate(_definition, config);
}
