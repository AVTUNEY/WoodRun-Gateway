namespace WoodRun.Schema.Tests.Entities.Services;

public sealed class ServicesHostAttributeTests
{
    [Fact(DisplayName = "must be a string")]
    public void Must_be_a_string() =>
        Assert.Equal("expected a string", ServicesFixture.Validate("""{"host": false}""").Errors!.GetMessage("host"));

    [Fact(DisplayName = "must be a non-empty string")]
    public void Must_be_a_non_empty_string() =>
        Assert.Equal("length must be at least 1", ServicesFixture.Validate("""{"host": ""}""").Errors!.GetMessage("host"));

    [Fact(DisplayName = "rejects invalid hostnames")]
    public void Rejects_invalid_hostnames()
    {
        foreach (var host in TestNames.InvalidHosts.Concat(["*example.com", "www.example*", "mock*bin.com"]))
        {
            var result = ServicesFixture.Validate(new JsonObject { ["host"] = host });
            Assert.Equal("invalid value: " + host, result.Errors!.GetMessage("host"));
        }
    }

    [Fact(DisplayName = "rejects values with a valid port")]
    public void Rejects_values_with_a_valid_port() =>
        Assert.Equal("must not have a port", ServicesFixture.Validate("""{"host": "example.com:80"}""").Errors!.GetMessage("host"));

    [Fact(DisplayName = "rejects values with an invalid port")]
    public void Rejects_values_with_an_invalid_port() =>
        Assert.Equal("must not have a port", ServicesFixture.Validate("""{"host": "example.com:1000000"}""").Errors!.GetMessage("host"));

    [Fact(DisplayName = "accepts valid hosts")]
    public void Accepts_valid_hosts()
    {
        foreach (var host in TestNames.ValidHosts.Append("example.test."))
        {
            var service = ServicesFixture.Service(host, "/");
            service.Remove("path");
            ErrorAssert.Valid(ServicesFixture.Validate(service));
        }
    }
}
