using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class WorkerStateUpdateFrequencyTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Load_RejectsValuesBelowOrEqualToZero(double value)
    {
        var result = TestConfiguration.Load(overrides: new() { ["worker_state_update_frequency"] = value });

        Assert.Null(result.Configuration);
        Assert.Equal("worker_state_update_frequency must be greater than 0", result.Error);
    }

    [Fact]
    public void Load_AcceptsDecimalNumbers()
    {
        var result = TestConfiguration.Load(overrides: new() { ["worker_state_update_frequency"] = 0.01 });

        Assert.Null(result.Error);
        Assert.Equal(0.01, result.Configuration!.Runtime.WorkerStateUpdateFrequency);
    }
}
