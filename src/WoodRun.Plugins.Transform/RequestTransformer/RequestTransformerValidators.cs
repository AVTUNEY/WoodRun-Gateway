using System.Text.Json.Nodes;
using WoodRun.Core.Tools;
using WoodRun.Pdk.Templates;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal static class RequestTransformerValidators
{
    public static CheckResult ValueTemplate(JsonNode node)
    {
        var (name, value) = TransformEntry.Split(node.GetValue<string>());
        if (name is null || string.IsNullOrEmpty(value))
        {
            return CheckResult.Fail($"key '{name}' has no value");
        }

        try
        {
            LuaTemplate.Compile(value);
            return CheckResult.Ok;
        }
        catch (FormatException exception)
        {
            return CheckResult.Fail($"value '{value}' is not in supported format, error:{exception.Message}");
        }
    }

    public static CheckResult Header(JsonNode node) => Headers(node, validateValue: false);

    public static CheckResult RenamedHeader(JsonNode node) => Headers(node, validateValue: true);

    private static CheckResult Headers(JsonNode node, bool validateValue)
    {
        var (name, value) = TransformEntry.Split(node.GetValue<string>());
        if (name is null || HttpTokens.FindHeaderNameError(name) is not null)
        {
            return CheckResult.Fail($"'{name}' is not a valid header");
        }

        return validateValue && (value is null || HttpTokens.FindHeaderNameError(value) is not null)
            ? CheckResult.Fail($"'{value}' is not a valid header")
            : CheckResult.Ok;
    }
}
