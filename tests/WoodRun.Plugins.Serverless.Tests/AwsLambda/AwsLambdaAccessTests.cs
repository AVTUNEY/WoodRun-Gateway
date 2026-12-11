using System.Net;
using System.Text.RegularExpressions;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed partial class AwsLambdaAccessTests(AwsLambdaAccessFixture fixture) : IClassFixture<AwsLambdaAccessFixture>
{
    private const string Form = "application/x-www-form-urlencoded";
    private const string FormBody = "key1=some_value_post1&key2=some_value_post2&key3=some_value_post3";

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with GET")]
    public async Task Invokes_with_get()
    {
        var response = await fixture.GetAsync("lambda.test");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value1", response.Json["key1"]!.GetValue<string>());
        Assert.Null(response.Header("X-Amz-Function-Error"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with GET, ignores route's service")]
    public async Task Invokes_with_get_ignoring_service()
    {
        var response = await fixture.GetAsync("lambda_ignore_service.test");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value1", response.Json["key1"]!.GetValue<string>());
        Assert.Null(response.Header("X-Amz-Function-Error"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST params")]
    public async Task Invokes_with_post_params()
    {
        var response = await fixture.PostAsync("lambda.test", "/post", FormBody, Form);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value_post1", response.Json["key1"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST json body")]
    public async Task Invokes_with_post_json()
    {
        var response = await fixture.PostAsync("lambda.test", "/post", """{"key1":"some_value_json1","key2":"some_value_json2","key3":"some_value_json3"}""", "application/json");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value_json1", response.Json["key1"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) passes empty json arrays unmodified")]
    public async Task Passes_empty_json_arrays_unmodified()
    {
        var response = await fixture.PostAsync("lambda.test", "/post", "[{}, []]", "application/json");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("[{},[]]", response.Body.Replace("\n", "", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST and both querystring and body params")]
    public async Task Invokes_with_query_and_body_params()
    {
        var response = await fixture.PostAsync("lambda.test", "/post?key1=from_querystring", "key2=some_value_post2&key3=some_value_post3", Form);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("from_querystring", response.Json["key1"]!.GetValue<string>());
    }

    [Theory(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with POST params and Event/DryRun invocation_type")]
    [InlineData("lambda2.test", HttpStatusCode.Accepted)]
    [InlineData("lambda3.test", HttpStatusCode.NoContent)]
    public async Task Invokes_with_invocation_type(string host, HttpStatusCode expected)
    {
        var response = await fixture.PostAsync(host, "/post", FormBody, Form);

        Assert.Equal(expected, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) errors on connection timeout")]
    public async Task Errors_on_connection_timeout() =>
        Assert.Equal(HttpStatusCode.InternalServerError, (await fixture.GetAsync("lambda4.test")).Status);

    [Theory(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with an unhandled function error")]
    [InlineData("lambda5.test", HttpStatusCode.OK)]
    [InlineData("lambda6.test", HttpStatusCode.Accepted)]
    [InlineData("lambda7.test", HttpStatusCode.NoContent)]
    [InlineData("lambda8.test", HttpStatusCode.PreconditionFailed)]
    public async Task Invokes_with_unhandled_function_error(string host, HttpStatusCode expected)
    {
        var response = await fixture.GetAsync(host);

        Assert.Equal(expected, response.Status);
        Assert.Equal("Unhandled", response.Header("X-Amz-Function-Error"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) returns server tokens with Via header")]
    public async Task Returns_server_tokens_with_via() =>
        Assert.Equal("2 woodrun/" + WoodRun.Core.ProductVersion.Current, (await fixture.GetAsync("lambda.test")).Header("Via"));

    [Fact(DisplayName = "Plugin: AWS Lambda (access) returns Content-Length header")]
    public async Task Returns_content_length() =>
        Assert.Equal(65, (await fixture.GetAsync("lambda.test")).ContentLength);

    [Fact(DisplayName = "Plugin: AWS Lambda (access) errors on bad region name (DNS resolution)")]
    public async Task Errors_on_bad_region() =>
        Assert.Equal(HttpStatusCode.InternalServerError, (await fixture.GetAsync("lambda15.test", "/get?key1=some_value1")).Status);

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with empty array")]
    public async Task Invokes_with_empty_array()
    {
        var legacy = await fixture.GetAsync("lambda26.test", "/get");
        var correct = await fixture.GetAsync("lambda27.test", "/get");

        Assert.Equal(HttpStatusCode.OK, legacy.Status);
        Assert.Contains("\"testbody\":{}", legacy.Body, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, correct.Status);
        Assert.Contains("\"testbody\":[]", correct.Body, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) invokes a Lambda function with legacy empty array mode and mutlivalueheaders")]
    public async Task Invokes_with_legacy_mode_and_multi_value_content_type()
    {
        var response = await fixture.GetAsync("lambda28.test", "/get");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("application/json+test", response.Header("Content-Type"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) fails when no region is set and no host is provided")]
    public async Task Fails_without_region() =>
        Assert.Equal(HttpStatusCode.InternalServerError, (await fixture.GetAsync("lambda18.test", "/get?key1=some_value1")).Status);

    [Fact(DisplayName = "Plugin: AWS Lambda (access) succeeds when region is set in config and not set in environment")]
    public async Task Succeeds_with_region_in_config()
    {
        var response = await fixture.GetAsync("lambda.test");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value1", response.Json["key1"]!.GetValue<string>());
        Assert.Null(response.Header("X-Amz-Function-Error"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) succeeds when region and host are set in config")]
    public async Task Succeeds_with_region_and_host()
    {
        var response = await fixture.GetAsync("lambda20.test");

        Assert.NotNull(response.Header("x-amzn-RequestId"));
        Assert.Equal("some_value1", response.Json["key1"]!.GetValue<string>());
        Assert.Null(response.Header("X-Amz-Function-Error"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) works with a forward proxy")]
    public async Task Works_with_forward_proxy()
    {
        var response = await fixture.GetAsync("lambda21.test", "/get?a=1&b=2");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("https", response.Json["vars"]!["scheme"]!.GetValue<string>());
        Assert.Contains(fixture.ForwardProxy.Targets, static target => target.StartsWith("lambda.us-east-1.amazonaws.com:", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) works normally by removing transfer encoding header when proxy integration mode")]
    public async Task Removes_transfer_encoding()
    {
        var response = await fixture.GetAsync("lambda24.test", "/get");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.Message.Headers.TransferEncodingChunked);
        Assert.Empty(response.HeaderValues("Transfer-Encoding"));
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (access) signs the Invoke request with SigV4")]
    public async Task Signs_the_invoke_request()
    {
        await fixture.GetAsync("lambda.test");

        var invocation = fixture.Harness.Lambda.Invocations.Last(static call => call.Path.Contains("sampleLambdaTest", StringComparison.Ordinal));
        Assert.Equal("POST", invocation.Method);
        Assert.Matches(SignatureHeader(), invocation.Headers["Authorization"]);
        Assert.Equal("RequestResponse", invocation.Headers["X-Amz-Invocation-Type"]);
        Assert.Equal("Tail", invocation.Headers["X-Amz-Log-Type"]);
        Assert.Equal("lambda.us-east-1.amazonaws.com:" + fixture.Harness.Lambda.Port, invocation.Headers["Host"]);
    }

    [GeneratedRegex(@"^AWS4-HMAC-SHA256 Credential=mock-key/\d{8}/us-east-1/lambda/aws4_request, SignedHeaders=content-length;host;x-amz-date;x-amz-invocation-type;x-amz-log-type, Signature=[0-9a-f]{64}$")]
    private static partial Regex SignatureHeader();
}
