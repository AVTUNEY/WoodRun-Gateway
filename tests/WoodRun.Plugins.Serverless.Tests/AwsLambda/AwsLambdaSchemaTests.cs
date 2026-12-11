using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Serverless.AwsLambda;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaSchemaTests
{
    private const string MutuallyRequired = "all or none of these fields must be set: 'config.aws_key', 'config.aws_secret'";

    private static readonly AwsLambdaDefinition _definition = new(PluginServices.Default);

    [Theory(DisplayName = "Plugin: AWS Lambda (schema) accepts")]
    [InlineData("""{"aws_region":"us-east-1","function_name":"my-function"}""")]
    [InlineData("""{"unhandled_status":412,"aws_region":"us-east-1","function_name":"my-function"}""")]
    [InlineData("""{"host":"my.lambda.host","function_name":"my-function"}""")]
    [InlineData("""{"function_name":"my-function"}""")]
    [InlineData("""{"host":"my.lambda.host","aws_region":"us-east-1","function_name":"my-function"}""")]
    public void Accepts_valid_configs(string config)
    {
        var result = PluginConfigValidator.Validate(_definition, config);

        Assert.Null(result.Errors);
        Assert.True(result.IsValid);
    }

    [Theory(DisplayName = "Plugin: AWS Lambda (schema) errors with Unhandled Response Status Code out of range")]
    [InlineData(99)]
    [InlineData(1000)]
    public void Rejects_unhandled_status_out_of_range(int status)
    {
        var result = PluginConfigValidator.Validate(_definition, $$"""{"unhandled_status":{{status}},"aws_region":"us-east-1","function_name":"my-function"}""");

        Assert.Equal("value should be between 100 and 999", result.ConfigError("unhandled_status")!.GetValue<string>());
        Assert.False(result.IsValid);
    }

    [Theory(DisplayName = "Plugin: AWS Lambda (schema) errors with only one of aws_key and aws_secret")]
    [InlineData("""{"aws_secret":"xx","aws_region":"us-east-1","function_name":"my-function"}""")]
    [InlineData("""{"aws_key":"xx","aws_region":"us-east-1","function_name":"my-function"}""")]
    public void Rejects_partial_credentials(string config)
    {
        var result = PluginConfigValidator.Validate(_definition, config);

        Assert.Equal(MutuallyRequired, result.Errors!.ToJson()["@entity"]![0]!.GetValue<string>());
        Assert.False(result.IsValid);
    }

    [Theory(DisplayName = "Plugin: AWS Lambda (schema) errors with a non-http proxy_url")]
    [InlineData("https")]
    [InlineData("ftp")]
    [InlineData("wss")]
    public void Rejects_non_http_proxy_url(string scheme)
    {
        var result = PluginConfigValidator.Validate(_definition, $$"""{"proxy_url":"{{scheme}}://squid:3128","aws_region":"us-east-1","function_name":"my-function"}""");

        Assert.NotNull(result.Errors);
        Assert.False(result.IsValid);
        Assert.Equal("proxy_url scheme must be http", result.Errors!.ToJson()["@entity"]![0]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: AWS Lambda (schema) fills defaults")]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"function_name":"my-function"}""").Entity!["config"]!;

        Assert.Equal(60000, config["timeout"]!.GetValue<double>());
        Assert.Equal(60000, config["keepalive"]!.GetValue<double>());
        Assert.Equal("woodrun", config["aws_role_session_name"]!.GetValue<string>());
        Assert.Equal("RequestResponse", config["invocation_type"]!.GetValue<string>());
        Assert.Equal("Tail", config["log_type"]!.GetValue<string>());
        Assert.Equal(443, config["port"]!.GetValue<double>());
        Assert.True(config["skip_large_bodies"]!.GetValue<bool>());
        Assert.True(config["base64_encode_body"]!.GetValue<bool>());
        Assert.Equal("v1", config["aws_imds_protocol_version"]!.GetValue<string>());
        Assert.Equal("legacy", config["empty_arrays_mode"]!.GetValue<string>());
    }
}
