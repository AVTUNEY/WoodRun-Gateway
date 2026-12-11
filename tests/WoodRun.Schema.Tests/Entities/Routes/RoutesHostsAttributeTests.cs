using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesHostsAttributeTests
{
    [Theory(DisplayName = "must be a string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_string(RouterFlavor flavor) => Assert.Equal("expected a string", HostError(flavor, JsonValue.Create(false)));

    [Theory(DisplayName = "must be a non-empty string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_non_empty_string(RouterFlavor flavor) =>
        Assert.Equal("length must be at least 1", HostError(flavor, JsonValue.Create("")));

    [Theory(DisplayName = "rejects invalid hostnames")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_invalid_hostnames(RouterFlavor flavor)
    {
        foreach (var host in TestNames.InvalidHosts)
        {
            Assert.Equal("invalid hostname: " + host, HostError(flavor, JsonValue.Create(host)));
        }
    }

    [Theory(DisplayName = "rejects values with an invalid port")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_values_with_an_invalid_port(RouterFlavor flavor) =>
        Assert.Equal("invalid port number", HostError(flavor, JsonValue.Create("example.com:1000000")));

    [Theory(DisplayName = "rejects invalid wildcard placement")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_invalid_wildcard_placement(RouterFlavor flavor)
    {
        foreach (var host in new[] { "*example.com", "www.example*", "mock*bin.com" })
        {
            Assert.Equal("invalid wildcard: must be placed at leftmost or rightmost label", HostError(flavor, JsonValue.Create(host)));
        }
    }

    [Theory(DisplayName = "rejects host with too many wildcards")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_host_with_too_many_wildcards(RouterFlavor flavor)
    {
        foreach (var host in new[] { "*.example.*", "**.example.com", "*.example*.*" })
        {
            Assert.Equal("invalid wildcard: must have at most one wildcard", HostError(flavor, JsonValue.Create(host)));
        }
    }

    [Theory(DisplayName = "accepts valid hosts")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_valid_hosts(RouterFlavor flavor)
    {
        foreach (var host in TestNames.ValidHosts.Concat(["example.com:80", "example.com:8080"]))
        {
            ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, RoutesFixture.HttpRoute("hosts", new JsonArray(host))));
        }
    }

    [Theory(DisplayName = "accepts hosts with valid wildcard")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_hosts_with_valid_wildcard(RouterFlavor flavor)
    {
        foreach (var host in new[] { "example.*", "*.example.org", "*.example.org:321" })
        {
            ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, RoutesFixture.HttpRoute("hosts", new JsonArray(host))));
        }
    }

    private static string? HostError(RouterFlavor flavor, JsonNode host)
    {
        var result = RoutesFixture.Validate(flavor, new JsonObject { ["hosts"] = new JsonArray(host), ["protocols"] = new JsonArray("http") });
        return result.Errors?.GetTree("hosts")?.GetMessage(1);
    }
}
