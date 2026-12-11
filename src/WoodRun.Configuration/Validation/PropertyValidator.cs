using System.Collections.Immutable;

namespace WoodRun.Configuration.Validation;

internal static class PropertyValidator
{
    private static readonly ImmutableArray<IConfigurationCheck> _checks =
    [
        new PropertyTypeCheck(),
        new TrustedCertificateCheck(),
        new PortMapCheck(),
        new ListenerCertificateCheck(),
        new ClientCertificateCheck(),
        new AdminGuiPathCheck(),
        new CipherSuiteCheck(),
        new HeaderCheck(),
        new DnsCheck(),
        new TrustedIpsCheck(),
        new PostgresCheck(),
        new ProxyServerCheck(),
        new RoleCheck(),
        new ClusterLimitsCheck(),
        new TracingCheck(),
        new RequestLimitCheck(),
        new IdentityCheck(),
    ];

    public static void Validate(ValidationContext context)
    {
        foreach (var check in _checks)
        {
            check.Check(context);
        }
    }
}
