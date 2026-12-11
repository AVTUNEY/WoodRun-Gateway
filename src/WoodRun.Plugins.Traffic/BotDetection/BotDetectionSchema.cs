using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.BotDetection;

internal static class BotDetectionSchema
{
    public const string Name = "bot-detection";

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
                    RegexList("allow", "An array of regular expressions that should be allowed. The regular expressions will be checked against the `User-Agent` header."),
                    RegexList("deny", "An array of regular expressions that should be denied. The regular expressions will be checked against the `User-Agent` header."),
                ],
            },
        ],
    };

    private static FieldDefinition RegexList(string name, string description) => new()
    {
        Name = name,
        Type = FieldType.Array,
        Elements = new FieldDefinition { Type = FieldType.String, IsRegex = true },
        Default = Literal.Json("[]"),
        Description = description,
    };
}
