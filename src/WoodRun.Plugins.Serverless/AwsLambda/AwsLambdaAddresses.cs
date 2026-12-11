using System.Net;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaAddresses
{
    public static string Text(IPAddress address) => (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
}
