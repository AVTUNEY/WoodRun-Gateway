using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaAssumeRoleTests
{
    private const string RoleArn = "arn:aws:iam::123456789012:role/lambda";
    private const string AssumeRoleXml = """<AssumeRoleResponse xmlns="https://sts.amazonaws.com/doc/2011-06-15/"><AssumeRoleResult><Credentials><AccessKeyId>ASIAROLE</AccessKeyId><SecretAccessKey>role-secret</SecretAccessKey><SessionToken>role-token</SessionToken><Expiration>2030-01-01T01:00:00Z</Expiration></Credentials></AssumeRoleResult></AssumeRoleResponse>""";

    [Fact(DisplayName = "Plugin: AWS Lambda invokes the function with credentials from aws_assume_role_arn")]
    public async Task Invokes_with_assumed_role()
    {
        var queries = new System.Collections.Concurrent.ConcurrentQueue<string>();
        await using var sts = await ServerlessKestrel.StartAsync(async context =>
        {
            queries.Enqueue(context.Request.QueryString.Value ?? "");
            await Microsoft.AspNetCore.Http.HttpResponseWritingExtensions.WriteAsync(context.Response, AssumeRoleXml, context.RequestAborted);
        }, tls: true);
        var dns = AwsLambdaHarness.Dns().Map("sts.us-east-1.amazonaws.com", IPAddress.Loopback).RewritePort(443, sts.Port);
        await using var harness = await AwsLambdaHarness.StartAsync(static port => AwsLambdaDeclarative.Config(("role.test", AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", $$"""{"aws_assume_role_arn":"{{RoleArn}}"}"""))), dns: dns);

        var response = await ServerlessRequests.GetAsync(harness.Proxy, "role.test", "/get?key1=v");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Contains("Action=AssumeRole", Assert.Single(queries), StringComparison.Ordinal);
        var invocation = Assert.Single(harness.Lambda.Invocations);
        Assert.Contains("Credential=ASIAROLE/", invocation.Headers["Authorization"], StringComparison.Ordinal);
        Assert.Equal("role-token", invocation.Headers["X-Amz-Security-Token"]);
        Assert.Equal("v", JsonNode.Parse(invocation.Body)!["key1"]!.GetValue<string>());
    }
}
