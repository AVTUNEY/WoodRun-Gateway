using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaForwardRequestTests(AwsLambdaAccessFixture fixture) : IClassFixture<AwsLambdaAccessFixture>
{
    private const string Path = "/post?key1=from_querystring";

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST and xml payload, custom header and query parameter")]
    public async Task Forwards_xml_payload()
    {
        var body = await ForwardAsync("lambda9.test", "<xml/>", "application/xml");

        Assert.Equal("POST", body["request_method"]!.GetValue<string>());
        Assert.Equal(Path, body["request_uri"]!.GetValue<string>());
        Assert.IsType<JsonObject>(body["request_uri_args"]);
        Assert.Equal("someheader", body["request_headers"]!["custom-header"]!.GetValue<string>());
        Assert.Equal("lambda9.test", body["request_headers"]!["host"]!.GetValue<string>());
        Assert.Equal("<xml/>", body["request_body"]!.GetValue<string>());
        Assert.IsType<JsonObject>(body["request_body_args"]);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST and json payload, custom header and query parameter")]
    public async Task Forwards_json_payload()
    {
        var body = await ForwardAsync("lambda10.test", """{"key2":"some_value"}""", "application/json");

        Assert.Equal("POST", body["request_method"]!.GetValue<string>());
        Assert.Null(body["request_uri"]);
        Assert.Null(body["request_uri_args"]);
        Assert.Equal("lambda10.test", body["request_headers"]!["host"]!.GetValue<string>());
        Assert.Equal("someheader", body["request_headers"]!["custom-header"]!.GetValue<string>());
        Assert.Equal("some_value", body["request_body_args"]!["key2"]!.GetValue<string>());
        Assert.IsType<JsonObject>(body["request_body_args"]);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST and txt payload, custom header and query parameter")]
    public async Task Forwards_text_payload()
    {
        var body = await ForwardAsync("lambda9.test", "some text", "text/plain");

        Assert.Equal("POST", body["request_method"]!.GetValue<string>());
        Assert.Equal(Path, body["request_uri"]!.GetValue<string>());
        Assert.IsType<JsonObject>(body["request_uri_args"]);
        Assert.Equal("someheader", body["request_headers"]!["custom-header"]!.GetValue<string>());
        Assert.Equal("lambda9.test", body["request_headers"]!["host"]!.GetValue<string>());
        Assert.Equal("some text", body["request_body"]!.GetValue<string>());
        Assert.Null(body["request_body_base64"]);
        Assert.IsType<JsonObject>(body["request_body_args"]);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST and binary payload and custom header")]
    public async Task Forwards_binary_payload()
    {
        var body = await ForwardAsync("lambda9.test", "01234", "application/octet-stream");

        Assert.Equal("POST", body["request_method"]!.GetValue<string>());
        Assert.Equal(Path, body["request_uri"]!.GetValue<string>());
        Assert.IsType<JsonObject>(body["request_uri_args"]);
        Assert.Equal("lambda9.test", body["request_headers"]!["host"]!.GetValue<string>());
        Assert.Equal("someheader", body["request_headers"]!["custom-header"]!.GetValue<string>());
        Assert.Equal(Convert.ToBase64String("01234"u8.ToArray()), body["request_body"]!.GetValue<string>());
        Assert.True(body["request_body_base64"]!.GetValue<bool>());
        Assert.IsType<JsonObject>(body["request_body_args"]);
    }

    private async Task<JsonNode> ForwardAsync(string host, string payload, string contentType)
    {
        var response = await fixture.PostAsync(host, Path, payload, contentType, ("custom-header", "someheader"));
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        return response.Json;
    }
}
