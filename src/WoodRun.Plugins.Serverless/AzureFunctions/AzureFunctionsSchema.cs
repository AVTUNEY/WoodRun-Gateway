using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Serverless.AzureFunctions;

internal static class AzureFunctionsSchema
{
    public const string Name = "azure-functions";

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
                    new FieldDefinition { Name = "timeout", Type = FieldType.Number, Default = 600000, Description = "Timeout in milliseconds before closing a connection to the Azure Functions server." },
                    new FieldDefinition { Name = "keepalive", Type = FieldType.Number, Default = 60000, Description = "Time in milliseconds during which an idle connection to the Azure Functions server lives before being closed." },
                    new FieldDefinition { Name = "https", Type = FieldType.Boolean, Default = true, Description = "Use of HTTPS to connect with the Azure Functions server." },
                    new FieldDefinition { Name = "https_verify", Type = FieldType.Boolean, Default = false, Description = "Set to `true` to authenticate the Azure Functions server." },
                    Secret("apikey", "The apikey to access the Azure resources. If provided, it is injected as the `x-functions-key` header."),
                    Secret("clientid", "The `clientid` to access the Azure resources. If provided, it is injected as the `x-functions-clientid` header."),
                    new FieldDefinition { Name = "appname", Type = FieldType.String, Required = true, Description = "The Azure app name." },
                    new FieldDefinition { Name = "hostdomain", Type = FieldType.String, Required = true, Default = "azurewebsites.net", Description = "The domain where the function resides." },
                    new FieldDefinition { Name = "routeprefix", Type = FieldType.String, Default = "api", Description = "Route prefix to use." },
                    new FieldDefinition { Name = "functionname", Type = FieldType.String, Required = true, Description = "Name of the Azure function to invoke." },
                ],
            },
        ],
    };

    private static FieldDefinition Secret(string name, string description) =>
        new() { Name = name, Type = FieldType.String, Encrypted = true, Referenceable = true, Description = description };
}
