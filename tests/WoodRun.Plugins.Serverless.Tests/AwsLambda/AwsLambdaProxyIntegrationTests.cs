using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaProxyIntegrationTests(AwsLambdaAccessFixture fixture) : IClassFixture<AwsLambdaAccessFixture>
{
    private const string Host = "lambda11.test";
    private const string Query = "/get?key1=some_value1&key2=some_value2&key3=some_value3";

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true sets proper status code on custom response from Lambda")]
    public async Task Sets_status_code()
    {
        var response = await fixture.PostJsonAsync(Host, new JsonObject { ["statusCode"] = 201 });

        Assert.Equal(HttpStatusCode.Created, response.Status);
        Assert.Equal(0, response.ContentLength);
        Assert.Null(response.Header("X-Custom-Header"));
        Assert.Equal("", response.Body);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true sets proper status code/headers/body on custom response from Lambda")]
    public async Task Sets_status_headers_and_body()
    {
        var body = """{"key1":"some_value_post1","key2":"some_value_post2","key3":"some_value_post3"}""";
        var response = await fixture.PostJsonAsync(Host, new JsonObject { ["statusCode"] = 201, ["body"] = body, ["headers"] = new JsonObject { ["X-Custom-Header"] = "Hello world!" } });

        Assert.Equal(HttpStatusCode.Created, response.Status);
        Assert.Equal(79, response.ContentLength);
        Assert.Equal("Hello world!", response.Header("X-Custom-Header"));
        Assert.Equal(body, response.Body);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true override duplicated headers with value from the custom response from Lambda")]
    public async Task Overrides_duplicated_headers()
    {
        var response = await fixture.PostJsonAsync(Host, new JsonObject { ["statusCode"] = 201, ["headers"] = new JsonObject { ["x-amzn-RequestId"] = "bar" } });

        Assert.Equal(HttpStatusCode.Created, response.Status);
        Assert.Equal("bar", response.Header("x-amzn-RequestId"));
    }

    [Theory(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true returns HTTP 502 when a custom response property is invalid")]
    [InlineData("""{"statusCode":"hello"}""")]
    [InlineData("""{"headers":"hello"}""")]
    [InlineData("""{"statusCode":201,"body":1234}""")]
    public async Task Returns_bad_gateway_for_invalid_properties(string custom)
    {
        var response = await fixture.PostJsonAsync(Host, JsonNode.Parse(custom)!);

        Assert.Equal(HttpStatusCode.BadGateway, response.Status);
        Assert.Equal("Bad Gateway", response.Json["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true do not throw error when 'multiValueHeaders' is JSON null")]
    public async Task Accepts_null_multi_value_headers()
    {
        var response = await fixture.PostJsonAsync(Host, new JsonObject { ["statusCode"] = 201, ["body"] = "test", ["multiValueHeaders"] = null });

        Assert.Equal(HttpStatusCode.Created, response.Status);
        Assert.Equal("test", response.Body);
    }

    [Theory(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true returns HTTP 502 with when response from lambda is not valid JSON or empty")]
    [InlineData("lambda12.test")]
    [InlineData("lambda13.test")]
    public async Task Returns_bad_gateway_for_invalid_responses(string host)
    {
        var response = await WoodRun.Plugins.Serverless.Tests.Support.ServerlessRequests.SendAsync(fixture.Proxy, HttpMethod.Post, host, "/post");

        Assert.Equal(HttpStatusCode.BadGateway, response.Status);
        Assert.Equal("Bad Gateway", response.Json["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true invokes a Lambda function with GET using serviceless route")]
    public async Task Invokes_serviceless_route()
    {
        var response = await fixture.GetAsync("lambda14.test", Query);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value1", response.Json["key1"]!.GetValue<string>());
        Assert.Null(response.Header("X-Amz-Function-Error"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true returns decoded base64 response from a Lambda function")]
    public async Task Decodes_base64_response()
    {
        var response = await fixture.GetAsync("lambda16.test", Query);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("test", response.Body);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true returns error response when isBase64Encoded is illegal from a Lambda function")]
    public async Task Rejects_illegal_base64_flag()
    {
        var response = await fixture.GetAsync("lambda22.test", Query);

        Assert.Equal(HttpStatusCode.BadGateway, response.Status);
        Assert.Contains("isBase64Encoded must be a boolean", response.Body, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true returns raw body when isBase64Encoded is set to false from a Lambda function")]
    public async Task Returns_raw_body_when_not_encoded()
    {
        var response = await fixture.GetAsync("lambda23.test", Query);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("dGVzdA=", response.Body);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) config.is_proxy_integration = true returns multivalueheaders response from a Lambda function")]
    public async Task Returns_multi_value_headers()
    {
        var response = await fixture.GetAsync("lambda17.test", Query);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("age"));
        Assert.Equal(["site1.com", "site2.com"], response.HeaderValues("Access-Control-Allow-Origin"));
    }
}
