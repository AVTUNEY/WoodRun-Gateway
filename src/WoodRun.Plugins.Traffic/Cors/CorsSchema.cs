using System.Text.Json.Nodes;
using WoodRun.Core.Patterns;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.Cors;

internal static class CorsSchema
{
    public const string Name = "cors";

    public static IReadOnlyList<string> Methods { get; } = ["GET", "HEAD", "PUT", "PATCH", "POST", "DELETE", "OPTIONS", "TRACE", "CONNECT"];

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.NoConsumer with { Name = "consumer" },
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition
                    {
                        Name = "origins",
                        Type = FieldType.Array,
                        Elements = new FieldDefinition { Type = FieldType.String, CustomValidator = AsteriskOrRegex },
                        Description = "List of allowed domains for the `Access-Control-Allow-Origin` header. If you want to allow all origins, add `*` as a single value to this configuration field. The accepted values can either be flat strings or PCRE regexes. NOTE: If you don't specify any allowed domains, all origins are allowed.",
                    },
                    StringArray("headers", "Value for the `Access-Control-Allow-Headers` header."),
                    StringArray("exposed_headers", "Value for the `Access-Control-Expose-Headers` header. If not specified, no custom headers are exposed."),
                    new FieldDefinition
                    {
                        Name = "methods",
                        Type = FieldType.Array,
                        Default = Literal.Json(System.Text.Json.JsonSerializer.Serialize(Methods, CorsJson.Default.IReadOnlyListString)),
                        Elements = new FieldDefinition { Type = FieldType.String, OneOf = [.. Methods.Select(static method => (Literal)method)] },
                        Description = "'Value for the `Access-Control-Allow-Methods` header. Available options include `GET`, `HEAD`, `PUT`, `PATCH`, `POST`, `DELETE`, `OPTIONS`, `TRACE`, `CONNECT`. By default, all options are allowed.'",
                    },
                    new FieldDefinition { Name = "max_age", Type = FieldType.Number, Description = "Indicates how long the results of the preflight request can be cached, in `seconds`." },
                    Flag("credentials", false, "Flag to determine whether the `Access-Control-Allow-Credentials` header should be sent with `true` as the value."),
                    Flag("private_network", false, "Flag to determine whether the `Access-Control-Allow-Private-Network` header should be sent with `true` as the value."),
                    Flag("preflight_continue", false, "A boolean value that instructs the plugin to proxy the `OPTIONS` preflight request to the Upstream service."),
                    Flag("allow_origin_absent", true, "A boolean value that skip cors response headers when origin header of request is empty"),
                ],
            },
        ],
    };

    private static FieldDefinition StringArray(string name, string description) =>
        new() { Name = name, Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.String }, Description = description };

    private static FieldDefinition Flag(string name, bool fallback, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Required = true, Default = fallback, Description = description };

    private static CheckResult AsteriskOrRegex(JsonNode value)
    {
        var text = value.GetValue<string>();
        return text == "*" || CompatRegex.Create(text, RegexDialect.Pcre).Regex is not null
            ? CheckResult.Ok
            : CheckResult.Fail($"'{text}' is not a valid regex");
    }
}
