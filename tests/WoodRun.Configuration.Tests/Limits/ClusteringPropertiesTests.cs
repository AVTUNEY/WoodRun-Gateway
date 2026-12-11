using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Limits;

public sealed class ClusteringPropertiesTests
{
    [Theory]
    [InlineData(100)]
    [InlineData(60)]
    public void Load_AcceptsPurgeDelaysFromSixtySeconds(double delay)
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["cluster_data_plane_purge_delay"] = delay });

        Assert.Equal(delay, configuration.Cluster.DataPlanePurgeDelay);
    }

    [Fact]
    public void Load_RejectsPurgeDelaysBelowSixtySeconds()
    {
        var result = TestConfiguration.Load(overrides: new() { ["cluster_data_plane_purge_delay"] = 59 });

        Assert.Null(result.Configuration);
        Assert.Equal("cluster_data_plane_purge_delay must be 60 or greater", result.Error);
    }

    [Theory]
    [InlineData(4194304)]
    [InlineData(8388608)]
    public void Load_AcceptsMaxPayloadsFromFourMegabytes(double payload)
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["cluster_max_payload"] = payload });

        Assert.Equal(payload, configuration.Cluster.MaxPayload);
    }

    [Fact]
    public void Load_RejectsMaxPayloadsBelowFourMegabytes()
    {
        var result = TestConfiguration.Load(overrides: new() { ["cluster_max_payload"] = 1048576 });

        Assert.Null(result.Configuration);
        Assert.Equal("cluster_max_payload must be 4194304 (4MB) or greater", result.Error);
    }
}
