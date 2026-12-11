namespace WoodRun.Schema.Tests.Entities.Upstreams;

public sealed class UpstreamsUpstreamAttributeTests
{
    [Fact(DisplayName = "requires a valid hostname")]
    public void Requires_a_valid_hostname()
    {
        foreach (var host in new[] { "http://ahostname.test", "ahostname-", "a hostname" })
        {
            var result = UpstreamsFixture.Validate(new JsonObject { ["name"] = "host.test", ["host_header"] = host }.ToJsonString());
            ErrorAssert.Equal(new JsonObject { ["host_header"] = "invalid hostname: " + host }.ToJsonString(), result);
        }
    }

    [Fact(DisplayName = "accepts valid hostnames")]
    public void Accepts_valid_hostnames()
    {
        ErrorAssert.Valid(UpstreamsFixture.Validate("""{"name": "host.test", "host_header": "ahostname"}"""));
        ErrorAssert.Valid(UpstreamsFixture.Validate("""{"name": "host.test", "host_header": "a.hostname.test"}"""));
    }
}
