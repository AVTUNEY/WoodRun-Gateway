using WoodRun.Schema.Definitions;

namespace WoodRun.Llm.Schemas;

internal static class LlmAuthFields
{
    public static FieldDefinition Record { get; } = new()
    {
        Name = "auth",
        Type = FieldType.Record,
        Required = false,
        Fields =
        [
            Text("header_name", "If AI model requires authentication via Authorization or API key header, specify its name here."),
            Secret("header_value", "Specify the full auth header value for 'header_name', for example 'Bearer key' or just 'key'."),
            Text("param_name", "If AI model requires authentication via query parameter, specify its name here."),
            Secret("param_value", "Specify the full parameter value for 'param_name'."),
            new() { Name = "param_location", Type = FieldType.String, Required = false, OneOf = ["query", "body"], Description = "Specify whether the 'param_name' and 'param_value' options go in a query string, or the POST form/JSON body." },
            Flag("azure_use_managed_identity", "Set true to use the Azure Cloud Managed Identity (or user-assigned identity) to authenticate with Azure-provider models."),
            Text("azure_client_id", "If azure_use_managed_identity is set to true, and you need to use a different user-assigned identity for this LLM instance, set the client ID."),
            Secret("azure_client_secret", "If azure_use_managed_identity is set to true, and you need to use a different user-assigned identity for this LLM instance, set the client secret."),
            Text("azure_tenant_id", "If azure_use_managed_identity is set to true, and you need to use a different user-assigned identity for this LLM instance, set the tenant ID."),
            Flag("gcp_use_service_account", "Use service account auth for GCP-based providers and models."),
            Text("gcp_service_account_json", "Set this field to the full JSON of the GCP service account to authenticate, if required. If null (and gcp_use_service_account is true), WoodRun will attempt to read from environment variable `GCP_SERVICE_ACCOUNT`."),
            Secret("aws_access_key_id", "Set this if you are using an AWS provider (Bedrock) and you are authenticating using static IAM User credentials. Setting this will override the AWS_ACCESS_KEY_ID environment variable for this plugin instance."),
            Secret("aws_secret_access_key", "Set this if you are using an AWS provider (Bedrock) and you are authenticating using static IAM User credentials. Setting this will override the AWS_SECRET_ACCESS_KEY environment variable for this plugin instance."),
            Flag("allow_override", "If enabled, the authorization header or parameter can be overridden in the request by the value configured in the plugin."),
        ],
    };

    private static FieldDefinition Text(string name, string description) =>
        new() { Name = name, Type = FieldType.String, Required = false, Referenceable = true, Description = description };

    private static FieldDefinition Secret(string name, string description) =>
        Text(name, description) with { Encrypted = true };

    private static FieldDefinition Flag(string name, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Required = false, Default = false, Description = description };
}
