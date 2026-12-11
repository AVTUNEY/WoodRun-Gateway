using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Transform.StandardWebhooks;

internal static class StandardWebhooksSchema
{
    public const string Name = "standard-webhooks";
    public const long DefaultToleranceSecond = 5 * 60;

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
                    new FieldDefinition { Name = "secret_v1", Type = FieldType.String, Required = true, Description = "Webhook secret", Referenceable = true, Encrypted = true },
                    new FieldDefinition
                    {
                        Name = "tolerance_second",
                        Type = FieldType.Integer,
                        Required = true,
                        Gt = -1,
                        Default = DefaultToleranceSecond,
                        Description = "Tolerance of the webhook timestamp in seconds. If the webhook timestamp is older than this number of seconds, it will be rejected with a '400' response.",
                    },
                ],
            },
        ],
    };
}
