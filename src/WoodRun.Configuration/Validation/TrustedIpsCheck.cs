using WoodRun.Configuration.Network;

namespace WoodRun.Configuration.Validation;

internal sealed class TrustedIpsCheck : IConfigurationCheck
{
    private const string Property = "trusted_ips";
    private const string UnixSocket = "unix:";
    private const string CpathProperty = "lua_package_cpath";

    public void Check(ValidationContext context)
    {
        if (context.Values[CpathProperty] is null)
        {
            context.Values.SetString(CpathProperty, string.Empty);
        }

        foreach (var address in context.Values.GetList(Property))
        {
            if (!IpRange.IsValidIpOrCidr(address) && address != UnixSocket)
            {
                context.AddError($"trusted_ips must be a comma separated list in the form of IPv4 or IPv6 address or CIDR block or 'unix:', got '{address}'");
            }
        }
    }
}
