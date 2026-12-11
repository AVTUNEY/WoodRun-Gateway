using System.Globalization;
using System.Net;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal static class ResponseRatelimitingLimitCheck
{
    public const string RemainingVideoSecond = "x-ratelimit-remaining-video-second";
    public const string LimitVideoSecond = "x-ratelimit-limit-video-second";

    public static async Task BlocksAfterLimitAsync(ResponseRatelimitingGateway gateway, string hostFormat, int limit, string? apiKey = null)
    {
        var path = ResponseRatelimitingGateway.Limit("video=1") + (apiKey is null ? "" : "&apikey=" + apiKey);
        for (var index = 1; index <= limit; index++)
        {
            Assert.Equal(HttpStatusCode.OK, (await gateway.GetAsync(Host(hostFormat, index), path)).Status);
        }

        var probe = "/response-headers" + (apiKey is null ? "" : "?apikey=" + apiKey);
        await gateway.WaitForRemainingAsync(Host(hostFormat, 1), probe, new Dictionary<string, double> { [RemainingVideoSecond] = 0 });

        var blocked = await gateway.GetAsync(Host(hostFormat, 1), path);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.Status);
        Assert.Equal(limit, blocked.Number(LimitVideoSecond));
        Assert.Equal(0, blocked.Number(RemainingVideoSecond));
    }

    private static string Host(string format, int index) => string.Format(CultureInfo.InvariantCulture, format, index);
}
