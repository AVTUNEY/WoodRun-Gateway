using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal static class AwsLambdaAccessRoutes
{
    private const string Forward = """{"forward_request_method":true,"forward_request_uri":true,"forward_request_headers":true,"forward_request_body":true}""";
    private const string ForwardWithoutUri = """{"forward_request_method":true,"forward_request_uri":false,"forward_request_headers":true,"forward_request_body":true}""";
    private const string ProxyIntegration = """{"is_proxy_integration":true}""";

    public static string Config(int port, int forwardProxyPort)
    {
        var config = JsonNode.Parse(AwsLambdaDeclarative.Config(Routes(port, forwardProxyPort)))!.AsObject();
        config["services"] = new JsonArray(ServiceWithRoute(port));
        return config.ToJsonString();
    }

    private static (string Host, JsonObject Plugin)[] Routes(int port, int forwardProxyPort) =>
        [
            ("lambda.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest")),
            ("lambda2.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"invocation_type":"Event"}""")),
            ("lambda3.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"invocation_type":"DryRun"}""")),
            ("lambda4.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"timeout":100}""")),
            ("lambda5.test", AwsLambdaDeclarative.Plugin(port, "functionWithUnhandledError")),
            ("lambda6.test", AwsLambdaDeclarative.Plugin(port, "functionWithUnhandledError", """{"invocation_type":"Event"}""")),
            ("lambda7.test", AwsLambdaDeclarative.Plugin(port, "functionWithUnhandledError", """{"invocation_type":"DryRun"}""")),
            ("lambda8.test", AwsLambdaDeclarative.Plugin(port, "functionWithUnhandledError", """{"unhandled_status":412}""")),
            ("lambda9.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", Forward)),
            ("lambda10.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", ForwardWithoutUri)),
            ("lambda11.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", ProxyIntegration)),
            ("lambda12.test", AwsLambdaDeclarative.Plugin(port, "functionWithBadJSON", ProxyIntegration)),
            ("lambda13.test", AwsLambdaDeclarative.Plugin(port, "functionWithNoResponse", ProxyIntegration)),
            ("lambda14.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest")),
            ("lambda15.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"aws_region":"ab-cdef-1"}""")),
            ("lambda16.test", AwsLambdaDeclarative.Plugin(port, "functionWithBase64EncodedResponse", ProxyIntegration)),
            ("lambda17.test", AwsLambdaDeclarative.Plugin(port, "functionWithMultiValueHeadersResponse", ProxyIntegration)),
            ("lambda18.test", AwsLambdaDeclarative.Plugin(port, "functionWithMultiValueHeadersResponse", """{"host":"custom.lambda.endpoint","is_proxy_integration":true}""").Without("aws_region")),
            ("lambda19.test", AwsLambdaDeclarative.Plugin(port, "functionWithMultiValueHeadersResponse", ProxyIntegration).Without("aws_region")),
            ("lambda20.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", """{"host":"custom.lambda.endpoint"}""")),
            ("lambda21.test", AwsLambdaDeclarative.Plugin(port, "functionEcho", $$"""{"proxy_url":"http://127.0.0.1:{{forwardProxyPort}}","keepalive":1}""")),
            ("lambda22.test", AwsLambdaDeclarative.Plugin(port, "functionWithIllegalBase64EncodedResponse", ProxyIntegration)),
            ("lambda23.test", AwsLambdaDeclarative.Plugin(port, "functionWithNotBase64EncodedResponse", ProxyIntegration)),
            ("lambda24.test", AwsLambdaDeclarative.Plugin(port, "functionWithTransferEncodingHeader", ProxyIntegration)),
            ("lambda26.test", AwsLambdaDeclarative.Plugin(port, "functionWithEmptyArray", """{"empty_arrays_mode":"legacy"}""")),
            ("lambda27.test", AwsLambdaDeclarative.Plugin(port, "functionWithEmptyArray", """{"empty_arrays_mode":"correct"}""")),
            ("lambda28.test", AwsLambdaDeclarative.Plugin(port, "functionWithArrayCTypeInMVHAndEmptyArray", """{"empty_arrays_mode":"legacy","is_proxy_integration":true}""")),
            ("lambda29.test", AwsLambdaDeclarative.Plugin(port, "functionWithNullMultiValueHeaders", ProxyIntegration)),
        ];

    private static JsonObject ServiceWithRoute(int port) => new()
    {
        ["name"] = "ignored-service",
        ["url"] = "http://127.0.0.1:9",
        ["routes"] = new JsonArray(new JsonObject
        {
            ["name"] = "with-service",
            ["hosts"] = new JsonArray("lambda_ignore_service.test"),
            ["plugins"] = new JsonArray(new JsonObject { ["name"] = "aws-lambda", ["config"] = AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest") }),
        }),
    };
}
