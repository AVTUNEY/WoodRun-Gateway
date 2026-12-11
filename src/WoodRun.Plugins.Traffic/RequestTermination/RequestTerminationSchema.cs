using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Traffic.RequestTermination;

internal static class RequestTerminationSchema
{
    public const string Name = "request-termination";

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
                    new FieldDefinition { Name = "status_code", Type = FieldType.Integer, Required = true, Default = 503, Between = new NumberRange(100, 599), Description = "The response code to send. Must be an integer between 100 and 599." },
                    new FieldDefinition { Name = "message", Type = FieldType.String, Description = "The message to send, if using the default response generator." },
                    new FieldDefinition { Name = "content_type", Type = FieldType.String, Description = "Content type of the raw response configured with `config.body`." },
                    new FieldDefinition { Name = "body", Type = FieldType.String, Description = "The raw response body to send. This is mutually exclusive with the `config.message` field." },
                    new FieldDefinition { Name = "echo", Type = FieldType.Boolean, Required = true, Default = false, Description = "When set, the plugin will echo a copy of the request back to the client. The main usecase for this is debugging. It can be combined with `trigger` in order to debug requests on live systems without disturbing real traffic." },
                    NetworkTypedefs.HeaderName with { Name = "trigger" },
                ],
                CustomValidator = Check,
            },
        ],
    };

    private static CheckResult Check(JsonNode config)
    {
        var message = IsPresent(config, "message");
        var contentType = IsPresent(config, "content_type");
        var body = IsPresent(config, "body");
        if (message && (contentType || body))
        {
            return CheckResult.Fail("message cannot be used with content_type or body");
        }

        if (contentType && !body)
        {
            return CheckResult.Fail("content_type requires a body");
        }

        var echo = config["echo"] is JsonValue echoValue && echoValue.TryGetValue<bool>(out var enabled) && enabled;
        return echo && (contentType || body) ? CheckResult.Fail("echo cannot be used with content_type and body") : CheckResult.Ok;
    }

    private static bool IsPresent(JsonNode config, string name) =>
        config[name] is JsonValue value && value.TryGetValue<string>(out var text) && text.Length > 0;
}
