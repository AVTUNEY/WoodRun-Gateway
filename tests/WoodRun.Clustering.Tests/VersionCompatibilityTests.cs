namespace WoodRun.Clustering.Tests;

public sealed class VersionCompatibilityTests
{
    [Theory]
    [InlineData("1.1.2", "1.1.2")]
    [InlineData("1.1.999", "1.1.2222")]
    [InlineData("1.2.0", "1.1.0")]
    [InlineData("1.9999.0", "1.1.33")]
    public void CheckVersion_SameMajorAndNotNewerMinor_IsNormal(string controlPlane, string dataPlane) =>
        Assert.Equal((null, VersionCompatibility.Normal), VersionCompatibility.CheckVersion(controlPlane, dataPlane));

    [Theory]
    [InlineData("1.0.0", "2.0.0")]
    [InlineData("2.0.0", "1.0.0")]
    [InlineData("1.0.0", "1.1.0")]
    public void CheckVersion_MismatchingVersion_IsIncompatible(string controlPlane, string dataPlane)
    {
        var (error, status) = VersionCompatibility.CheckVersion(controlPlane, dataPlane);

        Assert.NotNull(error);
        Assert.Equal(VersionCompatibility.VersionIncompatible, status);
    }

    [Fact]
    public void CheckVersion_NewerDataPlaneMinor_NamesTheOlderControlPlane() =>
        Assert.Equal(
            "data plane version 3.11.0 is incompatible with older control plane version 3.10.0",
            VersionCompatibility.CheckVersion("3.10.0", "3.11.0").Error);

    [Fact]
    public void CheckVersion_OtherMajor_NamesTheAcceptedMajor() =>
        Assert.Equal(
            "data plane version 2.8.0 is incompatible with control plane version 3.10.0 (3.x.y are accepted)",
            VersionCompatibility.CheckVersion("3.10.0", "2.8.0").Error);

    [Fact]
    public void CheckConfiguration_ConfiguredPluginMissingOnDataPlane_IsPluginSetIncompatible()
    {
        var (error, status) = VersionCompatibility.CheckConfiguration(
            new Dictionary<string, string> { ["key-auth"] = "3.10.0" },
            new HashSet<string> { "key-auth" },
            new Dictionary<string, string>());

        Assert.Equal("configured key-auth plugin 3.10.0 is missing from data plane", error);
        Assert.Equal(VersionCompatibility.PluginSetIncompatible, status);
    }

    [Fact]
    public void CheckConfiguration_NewerDataPlanePlugin_IsPluginVersionIncompatible()
    {
        var (_, status) = VersionCompatibility.CheckConfiguration(
            new Dictionary<string, string> { ["cors"] = "3.10.0" },
            new HashSet<string> { "cors" },
            new Dictionary<string, string> { ["cors"] = "3.11.0" });

        Assert.Equal(VersionCompatibility.PluginVersionIncompatible, status);
    }

    [Fact]
    public void CheckConfiguration_UnconfiguredPluginMissingOnDataPlane_IsNormal() =>
        Assert.Equal(
            VersionCompatibility.Normal,
            VersionCompatibility.CheckConfiguration(
                new Dictionary<string, string> { ["cors"] = "3.10.0" },
                new HashSet<string>(),
                new Dictionary<string, string>()).Status);
}
