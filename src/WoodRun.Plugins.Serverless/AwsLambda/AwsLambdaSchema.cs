using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static partial class AwsLambdaSchema
{
    public const string Name = "aws-lambda";
    public const string DefaultRoleSessionName = "woodrun";
    public const string LegacyEmptyArrays = "legacy";

    private const string ProxyUrlField = "config.proxy_url";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition { Name = "config", Type = FieldType.Record, Fields = AwsLambdaSchemaFields.All },
        ],
        EntityChecks =
        [
            new MutuallyRequiredCheck(["config.aws_key", "config.aws_secret"]),
            new CustomEntityCheck([ProxyUrlField], CheckProxyUrl),
        ],
    };

    private static CheckResult CheckProxyUrl(JsonObject entity)
    {
        var proxyUrl = entity["config"]?["proxy_url"];
        if (proxyUrl is not JsonValue value || !value.TryGetValue<string>(out var text))
        {
            return CheckResult.Ok;
        }

        var scheme = ProxyScheme().Match(text);
        return scheme.Success && scheme.Groups[1].Value != "http" ? CheckResult.Fail("proxy_url scheme must be http") : CheckResult.Ok;
    }

    [GeneratedRegex("^([^:]+)://")]
    private static partial Regex ProxyScheme();
}
