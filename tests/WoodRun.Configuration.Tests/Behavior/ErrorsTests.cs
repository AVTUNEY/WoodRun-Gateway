using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class ErrorsTests
{
    [Fact]
    public void Load_ReportsAMissingFile()
    {
        var result = TestConfiguration.Load("inexistent");

        Assert.Equal("no file at: inexistent", result.Error);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_ReturnsAllErrors()
    {
        var result = TestConfiguration.Load(overrides: new()
        {
            ["worker_consistency"] = "magical",
            ["ssl_cert_key"] = TestConfiguration.SpecKey,
        });

        Assert.Equal(2, result.Errors.Length);
        Assert.Null(result.Configuration);
        Assert.Contains("worker_consistency has an invalid value: 'magical' (strict, eventual)", result.Errors);
        Assert.Contains("ssl_cert must be specified", result.Errors);
    }
}
