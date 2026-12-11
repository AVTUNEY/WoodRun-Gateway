using static WoodRun.Plugins.Traffic.Tests.Acme.AcmeDeclarations;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeAccessDenyIpv4Fixture : AcmeAccessFixture
{
    protected override string AcmeConfig =>
        $$"""{"allow_any_domain":true,"enable_ipv4_common_name":false,"account_email":"test@test.com","api_uri":"https://api.acme.org","storage":"shm","domains":["{{DoDomain}}","*.subdomain.{{DoDomain}}"]}""";
}
