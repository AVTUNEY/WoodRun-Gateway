using WoodRun.Plugins.Observability.Statsd;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdStatusFilterTests
{
    [Theory(DisplayName = "Plugin: statsd (log_helper) should be true with any status code when allow_status_codes is nil")]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(401)]
    [InlineData(500)]
    public void Allows_every_status_without_ranges(int status) => Assert.True(new StatsdStatusFilter(null).Allows(status));

    [Theory(DisplayName = "Plugin: statsd (log_helper) should be true when status code is in allowed status code range")]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(203)]
    [InlineData(204)]
    public void Allows_status_in_range(int status) => Assert.True(new StatsdStatusFilter(["200-204"]).Allows(status));

    [Theory(DisplayName = "Plugin: statsd (log_helper) should be false when status code is not in between two configured ranges")]
    [InlineData(205)]
    [InlineData(301)]
    [InlineData(500)]
    public void Rejects_status_outside_ranges(int status) => Assert.False(new StatsdStatusFilter(["200-204", "400-404"]).Allows(status));

    [Fact]
    public void Empty_range_list_rejects_every_status() => Assert.False(new StatsdStatusFilter([]).Allows(200));

    [Theory]
    [InlineData("2000-3000", 0, true)]
    [InlineData("2000-3000", 301, false)]
    [InlineData("200-2999", 299, true)]
    [InlineData("200-2999", 300, false)]
    public void Splits_ranges_on_the_first_three_digit_pair(string range, int status, bool allowed) =>
        Assert.Equal(allowed, new StatsdStatusFilter([range]).Allows(status));

    [Fact]
    public void Range_without_three_digit_bounds_stops_the_check() =>
        Assert.False(new StatsdStatusFilter(["1-2", "200-299"]).Allows(200));

    [Fact]
    public void Earlier_matching_range_wins_over_an_unsplittable_one() =>
        Assert.True(new StatsdStatusFilter(["200-299", "1-2"]).Allows(200));
}
