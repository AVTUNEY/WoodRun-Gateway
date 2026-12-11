using System.Globalization;

namespace WoodRun.Plugins.Logging.Loggly;

internal static class LogglyMessage
{
    public const string SenderName = "woodrun";

    private const string Nil = "-";
    private const string PrivateEnterpriseNumber = "@41058";

    public static string Format(LogglyConfig config, int priority, DateTimeOffset now, string hostname, string json)
    {
        ArgumentNullException.ThrowIfNull(config);
        var tags = string.Join(' ', config.Tags.Select(static tag => "tag=\"" + tag + "\""));
        string[] parts =
        [
            "<" + priority.ToString(CultureInfo.InvariantCulture) + ">1",
            now.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            hostname,
            SenderName,
            Nil,
            Nil,
            "[" + config.Key + PrivateEnterpriseNumber,
            tags + "]",
            json,
        ];
        return string.Join(' ', parts);
    }
}
