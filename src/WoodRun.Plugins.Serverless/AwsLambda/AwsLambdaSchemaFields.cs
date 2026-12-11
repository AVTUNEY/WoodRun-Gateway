using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaSchemaFields
{
    public static IReadOnlyList<FieldDefinition> All { get; } =
    [
        new() { Name = "timeout", Type = FieldType.Number, Required = true, Default = 60000, Description = "An optional timeout in milliseconds when invoking the function." },
        new() { Name = "keepalive", Type = FieldType.Number, Required = true, Default = 60000, Description = "An optional value in milliseconds that defines how long an idle connection lives before being closed." },
        Secret("aws_key", "The AWS key credential to be used when invoking the function."),
        Secret("aws_secret", "The AWS secret credential to be used when invoking the function. "),
        Secret("aws_assume_role_arn", "The target AWS IAM role ARN used to invoke the Lambda function."),
        new() { Name = "aws_role_session_name", Type = FieldType.String, Default = AwsLambdaSchema.DefaultRoleSessionName, Description = "The identifier of the assumed role session." },
        NetworkTypedefs.Url with { Name = "aws_sts_endpoint_url" },
        NetworkTypedefs.Host with { Name = "aws_region" },
        new() { Name = "function_name", Type = FieldType.String, Required = false, Description = "The AWS Lambda function to invoke. Both function name and function ARN (including partial) are supported." },
        new() { Name = "qualifier", Type = FieldType.String, Description = "The qualifier to use when invoking the function." },
        new() { Name = "invocation_type", Type = FieldType.String, Required = true, Default = "RequestResponse", OneOf = ["RequestResponse", "Event", "DryRun"], Description = "The InvocationType to use when invoking the function. Available types are RequestResponse, Event, DryRun." },
        new() { Name = "log_type", Type = FieldType.String, Required = true, Default = "Tail", OneOf = ["Tail", "None"], Description = "The LogType to use when invoking the function. By default, None and Tail are supported." },
        NetworkTypedefs.Host with { Name = "host" },
        CommonTypedefs.Port with { Name = "port", Default = 443 },
        new() { Name = "disable_https", Type = FieldType.Boolean, Default = false },
        new() { Name = "unhandled_status", Type = FieldType.Integer, Between = new NumberRange(100, 999), Description = "The response status code to use (instead of the default 200, 202, or 204) in the case of an Unhandled Function Error." },
        Flag("forward_request_method", false, "An optional value that defines whether the original HTTP request method verb is sent in the request_method field of the JSON-encoded request."),
        Flag("forward_request_uri", false, "An optional value that defines whether the original HTTP request URI is sent in the request_uri field of the JSON-encoded request."),
        Flag("forward_request_headers", false, "An optional value that defines whether the original HTTP request headers are sent as a map in the request_headers field of the JSON-encoded request."),
        Flag("forward_request_body", false, "An optional value that defines whether the request body is sent in the request_body field of the JSON-encoded request. If the body arguments can be parsed, they are sent in the separate request_body_args field of the request. "),
        Flag("is_proxy_integration", false, "An optional value that defines whether the response format to receive from the Lambda to this format."),
        Flag("awsgateway_compatible", false, "An optional value that defines whether the plugin should wrap requests into the Amazon API gateway."),
        NetworkTypedefs.Url with { Name = "proxy_url" },
        Flag("skip_large_bodies", true, "An optional value that defines whether WoodRun should send large bodies that are buffered to disk"),
        Flag("base64_encode_body", true, "An optional value that Base64-encodes the request body."),
        new() { Name = "aws_imds_protocol_version", Type = FieldType.String, Required = true, Default = "v1", OneOf = ["v1", "v2"], Description = "Identifier to select the IMDS protocol version to use: `v1` or `v2`." },
        new() { Name = "empty_arrays_mode", Type = FieldType.String, Required = true, Default = AwsLambdaSchema.LegacyEmptyArrays, OneOf = [AwsLambdaSchema.LegacyEmptyArrays, "correct"], Description = "An optional value that defines whether WoodRun should send empty arrays (returned by Lambda function) as `[]` arrays or `{}` objects in JSON responses. The value `legacy` means WoodRun will send empty arrays as `{}` objects in response" },
    ];

    private static FieldDefinition Secret(string name, string description) =>
        new() { Name = name, Type = FieldType.String, Encrypted = true, Referenceable = true, Description = description };

    private static FieldDefinition Flag(string name, bool value, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Default = value, Description = description };
}
