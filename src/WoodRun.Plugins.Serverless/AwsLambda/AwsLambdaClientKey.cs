using System.Text;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaClientKey
{
    public static string For(AwsLambdaConfig config)
    {
        var key = new StringBuilder();
        Append(key, "timeout", LuaNumberText.Format(config.Timeout));
        Append(key, "keepalive", LuaNumberText.Format(config.Keepalive));
        Append(key, "aws_key", config.AwsKey);
        Append(key, "aws_secret", config.AwsSecret);
        Append(key, "aws_assume_role_arn", config.AwsAssumeRoleArn);
        Append(key, "aws_role_session_name", config.AwsRoleSessionName);
        Append(key, "aws_sts_endpoint_url", config.AwsStsEndpointUrl);
        Append(key, "aws_region", config.AwsRegion);
        Append(key, "host", config.Host);
        Append(key, "port", config.Port?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Append(key, "disable_https", config.DisableHttps ? "true" : null);
        Append(key, "proxy_url", config.ProxyUrl);
        Append(key, "aws_imds_protocol_version", config.AwsImdsProtocolVersion);
        return key.ToString();
    }

    private static void Append(StringBuilder key, string field, string? value)
    {
        if (value is not null)
        {
            key.Append(field).Append('=').Append(value).Append(';');
        }
    }
}
