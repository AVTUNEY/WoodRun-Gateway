using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed partial class AwsLambdaGatewayEventTests
{
    private const string Query = "?boolean&multi-query=first&single-query=hello%20world&multi-query=second";
    private const string GatewayCompatible = """{"awsgateway_compatible":true}""";

    [Theory(DisplayName = "[AWS Lambda] aws-gateway input serializes a request (regex, no-regex)")]
    [InlineData("~/(?<version>\\d+)/strip", "/123/strip/more", "abc.myhost.test", "abc", "version", "123")]
    [InlineData("/plain/strip", "/plain/strip/more", "def.myhost.test", "def", null, null)]
    public async Task Serializes_a_request(string routePath, string path, string host, string prefix, string? parameter, string? value)
    {
        await using var harness = await AwsLambdaHarness.StartAsync(port => Config(port, routePath, host));
        var request = $"GET {path}{Query} HTTP/1.1\r\nHost: {host}\r\nsingle-header: hello world\r\nmulti-header: first\r\nmulti-header: second\r\nuser-agent: curl/7.54.0\r\nContent-Length: 4\r\n\r\ntext";

        var (status, body) = await ServerlessRawHttp.SendAsync(harness.Gateway.Host.ProxyAddresses[0], request);

        Assert.Equal(200, status);
        var payload = JsonNode.Parse(body)!;
        Assert.Equal("1.0", payload["version"]!.GetValue<string>());
        Assert.Equal("GET", payload["httpMethod"]!.GetValue<string>());
        Assert.Equal(path, payload["path"]!.GetValue<string>());
        Assert.Null(payload["resource"]);
        Assert.Equal(parameter is null ? "{}" : $$"""{"{{parameter}}":"{{value}}"}""", payload["pathParameters"]!.ToJsonString());
        Assert.True(payload["isBase64Encoded"]!.GetValue<bool>());
        Assert.Equal(Convert.ToBase64String("text"u8.ToArray()), payload["body"]!.GetValue<string>());
        AssertHeaders(payload);
        AssertQuery(payload);
        AssertRequestContext(payload["requestContext"]!, path, host, prefix, "HTTP/1.1");
    }

    [Theory(DisplayName = "[AWS Lambda] aws-gateway input serializes a request with body type")]
    [InlineData(null)]
    [InlineData("application/json")]
    [InlineData("some-unknown-type-description")]
    public async Task Serializes_body_types(string? contentType)
    {
        await using var harness = await AwsLambdaHarness.StartAsync(static port => Config(port, "/plain/strip", "def.myhost.test"));
        var body = contentType == "application/json" ? """{ "text": "some text" }""" : "text";
        var type = contentType is null ? "" : $"Content-Type: {contentType}\r\n";
        var request = $"GET /plain/strip/more HTTP/1.0\r\nHost: def.myhost.test\r\n{type}user-agent: curl/7.54.0\r\nContent-Length: {body.Length}\r\n\r\n{body}";

        var (status, response) = await ServerlessRawHttp.SendAsync(harness.Gateway.Host.ProxyAddresses[0], request);

        Assert.Equal(200, status);
        var payload = JsonNode.Parse(response)!;
        Assert.Equal(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(body)), payload["body"]!.GetValue<string>());
        Assert.True(payload["isBase64Encoded"]!.GetValue<bool>());
        Assert.Equal(contentType, payload["headers"]!["content-type"]?.GetValue<string>());
        Assert.Equal("{}", payload["queryStringParameters"]!.ToJsonString());
        Assert.Equal("{}", payload["multiValueQueryStringParameters"]!.ToJsonString());
        Assert.Equal("{}", payload["pathParameters"]!.ToJsonString());
        AssertRequestContext(payload["requestContext"]!, "/plain/strip/more", "def.myhost.test", "def", "HTTP/1");
    }

    private static void AssertHeaders(JsonNode payload)
    {
        Assert.Equal("first", payload["headers"]!["multi-header"]!.GetValue<string>());
        Assert.Equal("hello world", payload["headers"]!["single-header"]!.GetValue<string>());
        Assert.Equal("curl/7.54.0", payload["headers"]!["user-agent"]!.GetValue<string>());
        Assert.Equal("""["first","second"]""", payload["multiValueHeaders"]!["multi-header"]!.ToJsonString());
        Assert.Equal("""["hello world"]""", payload["multiValueHeaders"]!["single-header"]!.ToJsonString());
        Assert.Equal("""["curl/7.54.0"]""", payload["multiValueHeaders"]!["user-agent"]!.ToJsonString());
    }

    private static void AssertQuery(JsonNode payload)
    {
        Assert.Equal("""{"boolean":true,"multi-query":"first","single-query":"hello world"}""", payload["queryStringParameters"]!.ToJsonString());
        Assert.Equal("""{"boolean":[true],"multi-query":["first","second"],"single-query":["hello world"]}""", payload["multiValueQueryStringParameters"]!.ToJsonString());
    }

    private static void AssertRequestContext(JsonNode context, string path, string host, string prefix, string protocol)
    {
        Assert.Equal(path, context["path"]!.GetValue<string>());
        Assert.Equal(protocol, context["protocol"]!.GetValue<string>());
        Assert.Equal("GET", context["httpMethod"]!.GetValue<string>());
        Assert.Equal(host, context["domainName"]!.GetValue<string>());
        Assert.Equal(prefix, context["domainPrefix"]!.GetValue<string>());
        Assert.Equal("127.0.0.1", context["identity"]!["sourceIp"]!.GetValue<string>());
        Assert.Equal("curl/7.54.0", context["identity"]!["userAgent"]!.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(context["requestId"]!.GetValue<string>()));
        Assert.Matches(RequestTime(), context["requestTime"]!.GetValue<string>());
        var epoch = context["requestTimeEpoch"]!.GetValue<double>();
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds((long)epoch).ToString("dd'/'MMM'/'yyyy':'HH':'mm':'ss '+0000'", System.Globalization.CultureInfo.InvariantCulture), context["requestTime"]!.GetValue<string>());
        Assert.Equal(path, context["resourcePath"]!.GetValue<string>());
    }

    private static string Config(int port, string routePath, string host)
    {
        var config = JsonNode.Parse(AwsLambdaDeclarative.Config((host, AwsLambdaDeclarative.Plugin(port, "sampleLambdaTest", GatewayCompatible))))!;
        config["routes"]![0]!["paths"] = new JsonArray(routePath);
        config["routes"]![0]!["strip_path"] = false;
        return config.ToJsonString();
    }

    [GeneratedRegex(@"^\d{2}/[A-Z][a-z]{2}/\d{4}:\d{2}:\d{2}:\d{2} \+0000$")]
    private static partial Regex RequestTime();
}
