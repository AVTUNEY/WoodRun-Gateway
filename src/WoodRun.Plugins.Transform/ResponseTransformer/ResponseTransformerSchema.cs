using System.Text.RegularExpressions;
using WoodRun.Plugins.Transform.RequestTransformer;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal static partial class ResponseTransformerSchema
{
    public const string Name = "response-transformer";

    private static readonly LuaPattern _colonPair = new("^[^:]+:.*$", ColonPair());

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    Record("remove", Strings() with { Name = "json" }, Strings() with { Name = "headers" }),
                    Record("rename", ColonStrings() with { Name = "json" }, ColonStrings(RequestTransformerValidators.RenamedHeader) with { Name = "headers" }),
                    TypedRecord("replace"),
                    TypedRecord("add"),
                    TypedRecord("append"),
                ],
            },
        ],
    };

    private static FieldDefinition TypedRecord(string name) =>
        Record(name, ColonStrings() with { Name = "json" }, JsonTypes(), ColonStrings() with { Name = "headers" });

    private static FieldDefinition Record(string name, params FieldDefinition[] fields) =>
        new() { Name = name, Type = FieldType.Record, Fields = fields };

    private static FieldDefinition JsonTypes() => Strings() with
    {
        Name = "json_types",
        Elements = new FieldDefinition { Type = FieldType.String, OneOf = ["boolean", "number", "string"] },
        Description = "List of JSON type names. Specify the types of the JSON values returned when appending\nJSON properties. Each string element can be one of: boolean, number, or string.",
    };

    private static FieldDefinition Strings() => new()
    {
        Type = FieldType.Array,
        Default = Literal.Json("[]"),
        Required = true,
        Elements = new FieldDefinition { Type = FieldType.String },
    };

    private static FieldDefinition ColonStrings(Func<System.Text.Json.Nodes.JsonNode, CheckResult>? validator = null) => Strings() with
    {
        Elements = new FieldDefinition { Type = FieldType.String, Match = _colonPair, CustomValidator = validator },
    };

    [GeneratedRegex(@"^[^:]+:[\s\S]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex ColonPair();
}
