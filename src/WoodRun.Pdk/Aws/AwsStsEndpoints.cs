using System.Text.RegularExpressions;

namespace WoodRun.Pdk.Aws;

internal static partial class AwsStsEndpoints
{
    private const string GlobalEndpoint = "https://sts.amazonaws.com";
    private const string GlobalSigningRegion = "us-east-1";
    private const string PublicSuffix = ".amazonaws.com";
    private const string VpcEndpointSuffix = ".vpce.amazonaws.com";

    public static (AwsEndpoint? Endpoint, string? Error) Resolve(string? region, string? explicitEndpoint, bool regional)
    {
        var (template, isGlobal) = region is null ? (GlobalEndpoint, true) : RegionRule(region);
        var endpoint = explicitEndpoint ?? template.Replace("{region}", region, StringComparison.Ordinal);
        var signingRegion = isGlobal ? GlobalSigningRegion : region!;
        if (regional && isGlobal)
        {
            if (region is null)
            {
                return (null, "region is required when using STS regional endpoints");
            }

            signingRegion = region;
            if (!IsVpcEndpoint(endpoint) && !RegionalStsDomain().IsMatch(endpoint))
            {
                if (!endpoint.EndsWith(PublicSuffix, StringComparison.Ordinal) || endpoint.Length == PublicSuffix.Length)
                {
                    return (null, "attempt to concatenate local 'pre' (a nil value)");
                }

                endpoint = endpoint[..^PublicSuffix.Length] + "." + region + PublicSuffix;
            }
        }

        return (Parse(endpoint, signingRegion), null);
    }

    private static (string Template, bool IsGlobal) RegionRule(string region)
    {
        var prefix = RegionPrefix(region);
        return prefix switch
        {
            "us-gov-*" => ("sts.{region}.amazonaws.com", false),
            "cn-*" => ("sts.{region}.amazonaws.com.cn", false),
            "us-iso-*" => ("sts.{region}.c2s.ic.gov", false),
            "us-isob-*" => ("sts.{region}.sc2s.sgov.gov", false),
            _ => (GlobalEndpoint, true),
        };
    }

    private static string? RegionPrefix(string region)
    {
        var parts = region.Split('-');
        return parts.Length < 3 ? null : string.Join('-', parts[..^2]) + "-*";
    }

    private static bool IsVpcEndpoint(string endpoint) =>
        endpoint.EndsWith(VpcEndpointSuffix, StringComparison.Ordinal) && endpoint.Length > VpcEndpointSuffix.Length;

    private static AwsEndpoint Parse(string endpoint, string signingRegion)
    {
        var separator = endpoint.IndexOf("://", StringComparison.Ordinal);
        var tls = separator < 0 || endpoint[..separator].Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        var authority = separator < 0 ? endpoint : endpoint[(separator + 3)..];
        var uri = new Uri((tls ? "https://" : "http://") + authority);
        var port = uri.IsDefaultPort ? AwsEndpoint.DefaultPort(tls) : uri.Port;
        return new AwsEndpoint(tls, uri.IdnHost, port, signingRegion);
    }

    [GeneratedRegex(@"sts\.(us|eu|ap|sa|ca|me)\-\w+\-\d+\.amazonaws\.com$|sts\.cn\-\w+\-\d+\.amazonaws\.com\.cn$")]
    private static partial Regex RegionalStsDomain();
}
