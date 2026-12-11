using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.Redirect;

internal static class RedirectSchema
{
    public const string Name = "redirect";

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
                    new FieldDefinition { Name = "status_code", Type = FieldType.Integer, Required = true, Default = 301, Between = new NumberRange(100, 599), Description = "The response code to send. Must be an integer between 100 and 599." },
                    NetworkTypedefs.Url with { Name = "location", Required = true, Description = "The URL to redirect to" },
                    new FieldDefinition { Name = "keep_incoming_path", Type = FieldType.Boolean, Default = false, Description = "Use the incoming request's path and query string in the redirect URL" },
                ],
            },
        ],
    };
}
