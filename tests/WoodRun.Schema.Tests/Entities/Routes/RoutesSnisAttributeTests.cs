using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesSnisAttributeTests
{
    public static TheoryData<RouterFlavor, string> SniProtocols { get; } = Combine();

    [Theory(DisplayName = "accepts valid SNIs for <protocol> Routes")]
    [MemberData(nameof(SniProtocols))]
    public void Accepts_valid_snis(RouterFlavor flavor, string protocol)
    {
        foreach (var sni in new[] { "example.org", "www.example.org" })
        {
            ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, Route($"[\"{protocol}\"]", sni)));
        }
    }

    [Theory(DisplayName = "rejects invalid SNIs")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_invalid_snis(RouterFlavor flavor)
    {
        foreach (var sni in new[] { "127.0.0.1", "example.org:80" })
        {
            var result = RoutesFixture.InsertAndValidate(flavor, Route("[\"tcp\", \"tls\"]", sni));
            ErrorAssert.Invalid(result);
            var message = EntityTestSchemas.Message(result, "snis", 1);
            Assert.True(message is "must not be an IP" or "must not have a port", message);
        }
    }

    [Theory(DisplayName = "rejects specifying 'snis' if 'protocols' does not have 'https', 'tls' or 'tls_passthrough'")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_snis_without_tls_protocols(RouterFlavor flavor) =>
        ErrorAssert.Equal(
            """
            {
              "@entity": ["'snis' can only be set when 'protocols' is 'grpcs', 'https', 'tls' or 'tls_passthrough'"],
              "snis": "length must be 0"
            }
            """,
            RoutesFixture.InsertAndValidate(flavor, Route("[\"tcp\", \"udp\"]", "example.org")));

    private static string Route(string protocols, string sni) =>
        $$"""{"protocols": {{protocols}}, "snis": ["{{sni}}"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }""";

    private static TheoryData<RouterFlavor, string> Combine()
    {
        var data = new TheoryData<RouterFlavor, string>();
        foreach (var flavor in new[] { RouterFlavor.Traditional, RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions })
        {
            foreach (var protocol in new[] { "tls", "https", "grpcs" })
            {
                data.Add(flavor, protocol);
            }
        }

        return data;
    }
}
