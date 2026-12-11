using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.AiPromptDecorator;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

public sealed class AiPromptDecoratorSchemaTests
{
    private const string AtLeastOne = "at least one of these fields must be non-empty: 'config.prompts.prepend', 'config.prompts.append'";

    private static readonly AiPromptDecoratorDefinition _definition = new(PluginServices.Default);

    [Fact(DisplayName = "ai-prompt-decorator: (schema) won't allow empty config object")]
    public void Rejects_empty_config()
    {
        var result = Validate("{}");

        Assert.False(result.IsValid);
        Assert.Equal(AtLeastOne, EntityError(result));
    }

    [Fact(DisplayName = "ai-prompt-decorator: (schema) won't allow both head and tail to be unset")]
    public void Rejects_empty_prompts()
    {
        var result = Validate("""{"prompts":{}}""");

        Assert.False(result.IsValid);
        Assert.Equal(AtLeastOne, EntityError(result));
    }

    [Fact(DisplayName = "ai-prompt-decorator: (schema) won't allow both allow_patterns and deny_patterns to be empty arrays")]
    public void Rejects_empty_arrays()
    {
        var result = Validate("""{"prompts":{"prepend":[],"append":[]}}""");

        Assert.False(result.IsValid);
        Assert.Equal(AtLeastOne, EntityError(result));
    }

    [Fact(DisplayName = "ai-prompt-decorator: (schema) allows prepend only")]
    public void Allows_prepend_only()
    {
        var result = Validate("""{"prompts":{"prepend":[{"role":"system","content":"Prepend text 1 here."}],"append":[]}}""");

        Assert.True(result.IsValid);
        Assert.Null(result.Errors);
    }

    [Fact(DisplayName = "ai-prompt-decorator: (schema) allows append only")]
    public void Allows_append_only()
    {
        var result = Validate("""{"prompts":{"prepend":[],"append":[{"role":"system","content":"Prepend text 1 here."}]}}""");

        Assert.True(result.IsValid);
        Assert.Null(result.Errors);
    }

    private static PluginValidation Validate(string config) => PluginConfigValidator.Validate(_definition, config);

    private static string? EntityError(PluginValidation result) => result.Errors?.ToJson()["@entity"]?[0]?.GetValue<string>();
}
