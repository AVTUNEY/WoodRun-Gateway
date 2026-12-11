namespace WoodRun.Schema.Tests.Entities.Services;

public sealed class ServicesTimeoutAttributesTests
{
    [Fact(DisplayName = "should not be zero")]
    public void Should_not_be_zero()
    {
        var result = ServicesFixture.Validate("""
            { "host": "example.com", "port": 80, "protocol": "https", "connect_timeout": 0, "read_timeout": 0, "write_timeout": 0 }
            """);

        ErrorAssert.Invalid(result);
        Assert.Equal("value should be between 1 and 2147483646", result.Errors!.GetMessage("connect_timeout"));
        Assert.Equal("value should be between 1 and 2147483646", result.Errors.GetMessage("read_timeout"));
        Assert.Equal("value should be between 1 and 2147483646", result.Errors.GetMessage("write_timeout"));
    }

    [Fact(DisplayName = "should be greater than zero")]
    public void Should_be_greater_than_zero()
    {
        var result = ServicesFixture.Validate("""
            {
              "host": "example.com", "port": 80, "protocol": "https", "connect_timeout": 1,
              "read_timeout": 10, "write_timeout": 100, "enabled": true
            }
            """);

        ErrorAssert.Valid(result);
    }
}
