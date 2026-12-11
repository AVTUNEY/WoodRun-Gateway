using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Logging.Tests.Loggly;

internal sealed partial record LogglyFrame(int Priority, DateTimeOffset Timestamp, string Hostname, string StructuredData, JsonNode Json)
{
    public static LogglyFrame Parse(string datagram)
    {
        var match = Format().Match(datagram);
        Assert.True(match.Success, datagram);
        return new LogglyFrame(
            int.Parse(match.Groups["priority"].Value, CultureInfo.InvariantCulture),
            DateTimeOffset.ParseExact(match.Groups["timestamp"].Value, "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
            match.Groups["hostname"].Value,
            match.Groups["data"].Value,
            JsonNode.Parse(match.Groups["json"].Value)!);
    }

    [GeneratedRegex(@"^<(?<priority>\d+)>1 (?<timestamp>\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ) (?<hostname>\S+) woodrun - - (?<data>\[[^\]]*\]) (?<json>\{.*\})$", RegexOptions.Singleline)]
    private static partial Regex Format();
}
