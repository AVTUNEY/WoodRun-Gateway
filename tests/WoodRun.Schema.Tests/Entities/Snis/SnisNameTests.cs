using WoodRun.Schema.Entities.Certificates;
using WoodRun.Schema.Entities.Snis;

namespace WoodRun.Schema.Tests.Entities.Snis;

public sealed class SnisNameTests
{
    private readonly EntitySchema _snis = CreateSnis();
    private readonly string _certificateId = Guid.NewGuid().ToString();

    [Fact(DisplayName = "accepts a hostname")]
    public void Accepts_a_hostname() => AssertAccepted("valid.name", "foo.valid.name", "bar.foo.valid.name");

    [Fact(DisplayName = "accepts a * for default certificate")]
    public void Accepts_a_star_for_default_certificate() => AssertAccepted("*");

    [Fact(DisplayName = "accepts wildcards")]
    public void Accepts_wildcards() =>
        AssertAccepted("*.wildcard.com", "wildcard.*", "test.wildcard.*", "foo.test.wildcard.*", "*.test.wildcard.com");

    [Fact(DisplayName = "rejects wrong wildcard placements")]
    public void Rejects_wrong_wildcard_placements() =>
        AssertRejected("wildcard must be leftmost or rightmost character", "foo.*.com", "foo.*.wildcard.com");

    [Fact(DisplayName = "rejects multiple wildcards")]
    public void Rejects_multiple_wildcards() =>
        AssertRejected("only one wildcard must be specified", "*.example.*", "*.foo.*.wildcard.com", "*.*.wildcard.*");

    [Fact(DisplayName = "rejects wildcard with port")]
    public void Rejects_wildcard_with_port()
    {
        foreach (var name in new[] { "*.wildcard.com:8000", "wildcard.*:80", "test.wildcard.*:80", "test.wildcard.com:*" })
        {
            var message = Validate(name).Errors?.GetMessage("name");
            Assert.True(
                message is "must not have a port" or "invalid value: test.wildcard.com:wildcard" or "wildcard must be leftmost or rightmost character",
                message);
        }
    }

    [Fact(DisplayName = "rejects a hostname with a port")]
    public void Rejects_a_hostname_with_a_port() => AssertRejected("must not have a port", "valid.name:8000", "foo.valid.name:443");

    [Fact(DisplayName = "rejects a hostname with an IP")]
    public void Rejects_a_hostname_with_an_ip() => AssertRejected("must not be an IP", "127.0.0.1", "10.0.0.1", "10.0.0.1:8001", "::1");

    [Fact(DisplayName = "rejects non-hostname values")]
    public void Rejects_non_hostname_values() => AssertRejected("invalid value: example^com", "example^com");

    private void AssertAccepted(params string[] names)
    {
        foreach (var name in names)
        {
            ErrorAssert.Valid(Validate(name));
        }
    }

    private void AssertRejected(string message, params string[] names)
    {
        foreach (var name in names)
        {
            ErrorAssert.Equal(new JsonObject { ["name"] = message }.ToJsonString(), Validate(name));
        }
    }

    private ValidationResult Validate(string name) =>
        _snis.Validate(EntityTestSchemas.Insert(_snis, new JsonObject { ["name"] = name, ["certificate"] = new JsonObject { ["id"] = _certificateId } }));

    private static EntitySchema CreateSnis()
    {
        var registry = new SchemaRegistry();
        EntityTestSchemas.Plain(registry, CertificatesDefinition.Definition);
        return EntityTestSchemas.Plain(registry, SnisDefinition.Definition);
    }
}
