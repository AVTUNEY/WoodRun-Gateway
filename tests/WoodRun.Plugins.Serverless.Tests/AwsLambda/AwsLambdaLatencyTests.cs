using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaLatencyTests
{
    [Fact(DisplayName = "Plugin: AWS Lambda (access) With latency invokes a Lambda function with GET and latency")]
    public async Task Excludes_lambda_latency_from_gateway_latency()
    {
        await using var receiver = await AwsLambdaLogReceiver.StartAsync();
        await using var harness = await AwsLambdaHarness.StartAsync(port => Config(port, receiver.Port), new Dictionary<string, string> { ["AWS_REGION"] = "us-east-1" });

        var response = await ServerlessRequests.GetAsync(harness.Proxy, "lambda25.test", "/get");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var entry = JsonNode.Parse(await receiver.NextAsync())!;
        var log = entry is JsonArray batch ? batch[0]! : entry;
        Assert.True(log["latencies"]!["gateway"]!.GetValue<double>() < log["latencies"]!["proxy"]!.GetValue<double>());
    }

    private static string Config(int lambdaPort, int logPort)
    {
        var config = JsonNode.Parse(AwsLambdaDeclarative.Config(("lambda25.test", AwsLambdaDeclarative.Plugin(lambdaPort, "functionWithLatency"))))!;
        config["routes"]![0]!["plugins"]!.AsArray().Add(new JsonObject
        {
            ["name"] = "http-log",
            ["config"] = new JsonObject { ["http_endpoint"] = "http://127.0.0.1:" + logPort },
        });
        return config.ToJsonString();
    }
}
