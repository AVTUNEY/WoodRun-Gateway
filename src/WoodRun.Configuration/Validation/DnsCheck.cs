using System.Collections.Frozen;
using WoodRun.Configuration.Network;

namespace WoodRun.Configuration.Validation;

internal sealed class DnsCheck : IConfigurationCheck
{
    private static readonly FrozenSet<string> _recordTypes = new[] { "LAST", "A", "AAAA", "CNAME", "SRV" }.ToFrozenSet(StringComparer.Ordinal);
    private static readonly FrozenSet<string> _families = new[] { "A", "AAAA", "SRV" }.ToFrozenSet(StringComparer.Ordinal);

    public void Check(ValidationContext context)
    {
        CheckServers(context, "dns_resolver");
        CheckHostsFile(context, "dns_hostsfile");
        CheckNames(context, "dns_order", _recordTypes);
        CheckServers(context, "resolver_address");
        CheckHostsFile(context, "resolver_hosts_file");
        CheckNames(context, "resolver_family", _families);
    }

    private static void CheckServers(ValidationContext context, string property)
    {
        foreach (var server in context.Values.GetList(property))
        {
            if (HostAddress.Normalize(server) is null or { Type: AddressType.Name })
            {
                context.AddError($"{property} must be a comma separated list in the form of IPv4/6 or IPv4/6:port, got '{server}'");
            }
        }
    }

    private static void CheckHostsFile(ValidationContext context, string property)
    {
        if (context.Values.GetString(property) is { } path && !context.FileSystem.IsFile(path))
        {
            context.AddError(property + ": file does not exist");
        }
    }

    private static void CheckNames(ValidationContext context, string property, FrozenSet<string> allowed)
    {
        foreach (var name in context.Values.GetList(property))
        {
            if (!allowed.Contains(name.ToUpperInvariant()))
            {
                context.AddError($"{property}: invalid entry '{name}'");
            }
        }
    }
}
