using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaRequestUtilTests(AwsLambdaRequestUtilFixture fixture) : IClassFixture<AwsLambdaRequestUtilFixture>
{
    private const string Path = "/get?key1=some_value1&key2=some_value2&key3=some_value3";

    private static readonly string _large = new('a', 32 * 1024);
    private static readonly string _small = new('a', 1024);

    [Theory(DisplayName = "[AWS Lambda] request-util plain: when skip_large_bodies is true/false")]
    [InlineData("plain.skipfile.test", true, "")]
    [InlineData("plain.skipfile.test", false, null)]
    [InlineData("plain.readfile.test", true, null)]
    [InlineData("plain.readfile.test", false, null)]
    public async Task Plain_serialization(string host, bool large, string? expected)
    {
        var body = large ? _large : _small;

        var payload = await SendAsync(host, body);

        Assert.Equal(expected ?? Base64(body), payload["request_body"]!.GetValue<string>());
    }

    [Theory(DisplayName = "[AWS Lambda] aws-gw: when skip_large_bodies is true/false")]
    [InlineData("gw.skipfile.test", true, "")]
    [InlineData("gw.skipfile.test", false, null)]
    [InlineData("gw.readfile.test", true, null)]
    [InlineData("gw.readfile.test", false, null)]
    public async Task Gateway_serialization(string host, bool large, string? expected)
    {
        var body = large ? _large : _small;

        var payload = await SendAsync(host, body);

        Assert.Equal(expected ?? Base64(body), payload["body"]!.GetValue<string>());
    }

    [Fact(DisplayName = "[AWS Lambda] request-util base64 body encoding enabled")]
    public async Task Base64_enabled() =>
        Assert.Equal(Base64("encodemeplease"), (await SendAsync("base.sixtyfour.test", "encodemeplease"))["request_body"]!.GetValue<string>());

    [Fact(DisplayName = "[AWS Lambda] request-util base64 body encoding disabled")]
    public async Task Base64_disabled() =>
        Assert.Equal("donotencodemeplease", (await SendAsync("notbase.sixtyfour.test", "donotencodemeplease"))["request_body"]!.GetValue<string>());

    [Fact(DisplayName = "[AWS Lambda] request-util serviceless plugin serviceless")]
    public async Task Serviceless()
    {
        var response = await ServerlessRequests.SendAsync(fixture.Harness.Proxy, HttpMethod.Get, "gw.serviceless.test", Path, "encodemeplease");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
    }

    private async Task<JsonNode> SendAsync(string host, string body)
    {
        var response = await ServerlessRequests.SendAsync(fixture.Harness.Proxy, HttpMethod.Get, host, Path, body);
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        return response.Json;
    }

    private static string Base64(string text) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text));
}
