using WoodRun.Plugins.Traffic.ResponseRatelimiting;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingIncrementsTests
{
    private static readonly ResponseRatelimitingName[] _names =
    [
        new("video", "X-RateLimit-Remaining-video", "", []),
        new("image", "X-RateLimit-Remaining-image", "", []),
    ];

    [Theory]
    [InlineData("video=2, image=1", 2.0, 1.0)]
    [InlineData(" video = 3 ", 3.0, null)]
    [InlineData("video=1,unknown=4", 1.0, null)]
    [InlineData("video=0x10", 16.0, null)]
    [InlineData("video=1.5", 1.5, null)]
    [InlineData("video=-1", -1.0, null)]
    [InlineData("video=1=2", null, null)]
    [InlineData("video", null, null)]
    [InlineData("video=abc", null, null)]
    [InlineData("video=2,video=nope", null, null)]
    [InlineData("image=1,image=5", null, 5.0)]
    public void Parses_like_the_reference(string header, double? video, double? image)
    {
        var increments = ResponseRatelimitingIncrements.Parse(header, _names)!;

        Assert.Equal(video, increments[0]);
        Assert.Equal(image, increments[1]);
    }

    [Fact]
    public void A_missing_header_means_no_increments() =>
        Assert.Null(ResponseRatelimitingIncrements.Parse(null, _names));
}
