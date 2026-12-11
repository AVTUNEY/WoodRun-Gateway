using System.Net;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaRegionEnvironmentTests
{
    [Fact(DisplayName = "Plugin: AWS Lambda (access) AWS_REGION environment is set use ENV value when no region nor host is set")]
    public async Task Uses_environment_region()
    {
        await using var harness = await AwsLambdaHarness.StartAsync(
            static port => AwsLambdaDeclarative.Config(("lambda19.test", AwsLambdaDeclarative.Plugin(port, "functionWithMultiValueHeadersResponse", """{"is_proxy_integration":true}""").Without("aws_region"))),
            new Dictionary<string, string> { ["AWS_REGION"] = "us-east-1" });

        var response = await ServerlessRequests.GetAsync(harness.Proxy, "lambda19.test", "/get?key1=some_value1");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("age"));
        Assert.Equal(["site1.com", "site2.com"], response.HeaderValues("Access-Control-Allow-Origin"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) AWS_DEFAULT_REGION is used when AWS_REGION is not set")]
    public async Task Uses_default_region_variable()
    {
        await using var harness = await AwsLambdaHarness.StartAsync(
            static port => AwsLambdaDeclarative.Config(("lambda19.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest").Without("aws_region"))),
            new Dictionary<string, string> { ["AWS_DEFAULT_REGION"] = "us-east-1" });

        var response = await ServerlessRequests.GetAsync(harness.Proxy, "lambda19.test", "/get?key1=some_value1");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("some_value1", response.Json["key1"]!.GetValue<string>());
    }
}
