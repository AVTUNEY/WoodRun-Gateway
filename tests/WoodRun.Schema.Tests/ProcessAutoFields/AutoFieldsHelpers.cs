using System.Globalization;
using System.Text.Json;

namespace WoodRun.Schema.Tests.ProcessAutoFields;

internal static class AutoFieldsHelpers
{
    private static readonly FieldType[] _internalTypes = [FieldType.Unset, FieldType.Any, FieldType.Unknown];

    public static JsonSchemaOptions StringJsonSchema { get; } = new() { Inline = ValidateString };

    public static void AssertAllTypesCovered(IReadOnlyList<FieldDefinition> fields)
    {
        var covered = fields.Select(static field => field.Type).Append(FieldType.Foreign).ToHashSet();
        foreach (var type in Enum.GetValues<FieldType>().Except(_internalTypes))
        {
            Assert.Contains(type, covered);
        }
    }

    public static void AssertNumber(JsonNode? node)
    {
        Assert.NotNull(node);
        Assert.Equal(JsonValueKind.Number, node.GetValueKind());
    }

    public static double Number(JsonNode? node)
    {
        AssertNumber(node);
        return double.Parse(node!.ToJsonString(), CultureInfo.InvariantCulture);
    }

    public static void AssertNullField(JsonObject data, string name)
    {
        Assert.True(data.ContainsKey(name), $"expected '{name}' to be present as null");
        Assert.Null(data[name]);
    }

    private static CheckResult ValidateString(JsonNode? value) =>
        value?.GetValueKind() == JsonValueKind.String
            ? CheckResult.Ok
            : CheckResult.Fail("wrong type: expected string, got number");
}
