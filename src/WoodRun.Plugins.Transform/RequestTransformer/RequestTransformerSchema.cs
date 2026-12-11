using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal static partial class RequestTransformerSchema
{
    public const string Name = "request-transformer";

    private static readonly LuaPattern _colonPair = new("^[^:]+:.*$", ColonPair());

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.Protocols with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    CommonTypedefs.HttpMethod with { Name = "http_method" },
                    Record("remove", Strings(), Strings(RequestTransformerValidators.Header), Strings()),
                    Record("rename", Strings(RequestTransformerValidators.ValueTemplate), ColonStrings(RequestTransformerValidators.RenamedHeader), Strings(RequestTransformerValidators.ValueTemplate)),
                    Record("replace", Strings(RequestTransformerValidators.ValueTemplate), ColonStrings(RequestTransformerValidators.Header), Strings(RequestTransformerValidators.ValueTemplate), new FieldDefinition { Name = "uri", Type = FieldType.String }),
                    Record("add", Strings(RequestTransformerValidators.ValueTemplate), ColonStrings(RequestTransformerValidators.Header), Strings(RequestTransformerValidators.ValueTemplate)),
                    Record("append", Strings(RequestTransformerValidators.ValueTemplate), ColonStrings(RequestTransformerValidators.Header), Strings(RequestTransformerValidators.ValueTemplate)),
                ],
            },
        ],
    };

    private static FieldDefinition Record(string name, FieldDefinition body, FieldDefinition headers, FieldDefinition querystring, FieldDefinition? uri = null) => new()
    {
        Name = name,
        Type = FieldType.Record,
        Fields = uri is null
            ? [body with { Name = "body" }, headers with { Name = "headers" }, querystring with { Name = "querystring" }]
            : [body with { Name = "body" }, headers with { Name = "headers" }, querystring with { Name = "querystring" }, uri],
    };

    private static FieldDefinition Strings(Func<System.Text.Json.Nodes.JsonNode, CheckResult>? validator = null) => new()
    {
        Type = FieldType.Array,
        Default = Literal.Json("[]"),
        Required = true,
        Elements = new FieldDefinition { Type = FieldType.String, CustomValidator = validator },
    };

    private static FieldDefinition ColonStrings(Func<System.Text.Json.Nodes.JsonNode, CheckResult> validator) => Strings(validator) with
    {
        Elements = new FieldDefinition { Type = FieldType.String, Match = _colonPair, CustomValidator = validator },
    };

    [GeneratedRegex(@"^[^:]+:[\s\S]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex ColonPair();
}
