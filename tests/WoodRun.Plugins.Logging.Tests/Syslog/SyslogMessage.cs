using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Logging.Tests.Syslog;

internal sealed partial record SyslogMessage(int Priority, string Timestamp, int ProcessId, JsonNode Json)
{
    public static SyslogMessage Parse(string datagram)
    {
        var match = Format().Match(datagram);
        Assert.True(match.Success, datagram);
        return new SyslogMessage(
            int.Parse(match.Groups["priority"].Value, CultureInfo.InvariantCulture),
            match.Groups["timestamp"].Value,
            int.Parse(match.Groups["pid"].Value, CultureInfo.InvariantCulture),
            JsonNode.Parse(match.Groups["json"].Value)!);
    }

    [GeneratedRegex(@"^<(?<priority>\d+)>(?<timestamp>[A-Z][a-z]{2} [ \d]\d \d\d:\d\d:\d\d) woodrun\[(?<pid>\d+)\]: (?<json>\{.*\})$", RegexOptions.Singleline)]
    private static partial Regex Format();
}
