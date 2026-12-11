namespace WoodRun.Schema.Tests.Entities.Services;

public sealed class ServicesNameAttributeTests
{
    [Fact(DisplayName = "must be a string")]
    public void Must_be_a_string() =>
        Assert.Equal("expected a string", ServicesFixture.Validate("""{"name": false}""").Errors!.GetMessage("name"));

    [Fact(DisplayName = "must be a non-empty string")]
    public void Must_be_a_non_empty_string() =>
        Assert.Equal("length must be at least 1", ServicesFixture.Validate("""{"name": ""}""").Errors!.GetMessage("name"));

    [Fact(DisplayName = "rejects invalid names")]
    public void Rejects_invalid_names()
    {
        foreach (var name in TestNames.Invalid)
        {
            var result = ServicesFixture.Validate(new JsonObject { ["url"] = "http://example.com", ["name"] = name });
            ErrorAssert.Invalid(result);
            Assert.Contains("invalid", result.Errors!.GetMessage("name"), StringComparison.Ordinal);
        }
    }

    [Fact(DisplayName = "accepts valid names")]
    public void Accepts_valid_names()
    {
        foreach (var name in TestNames.Valid)
        {
            var service = new JsonObject { ["protocol"] = "http", ["host"] = "example.com", ["port"] = 80, ["name"] = name, ["enabled"] = true };
            ErrorAssert.Valid(ServicesFixture.Validate(service));
        }
    }
}
