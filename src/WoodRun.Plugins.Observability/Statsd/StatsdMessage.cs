using System.Text;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability.Statsd;

internal static class StatsdMessage
{
    private const double FullSampleRate = 1;

    public static string Create(string prefix, string stat, string delta, string kind, double? sampleRate, IReadOnlyList<KeyValuePair<string, string>>? tags, string? tagStyle)
    {
        var rate = sampleRate is { } value && value != FullSampleRate ? "|@" + LuaNumberText.Format(value) : "";
        if (tagStyle is null || tags is null)
        {
            return $"{prefix}.{stat}:{delta}|{kind}{rate}";
        }

        return tagStyle switch
        {
            StatsdTagStyles.Dogstatsd => $"{prefix}.{stat}:{delta}|{kind}{rate}|#{Join(tags, ':')}",
            StatsdTagStyles.Influxdb => $"{prefix}.{stat},{Join(tags, '=')}:{delta}|{kind}{rate}",
            StatsdTagStyles.Librato => $"{prefix}.{stat}#{Join(tags, '=')}:{delta}|{kind}{rate}",
            _ => $"{prefix}.{stat}[{Join(tags, '=')}]:{delta}|{kind}{rate}",
        };
    }

    private static string Join(IReadOnlyList<KeyValuePair<string, string>> tags, char separator)
    {
        var text = new StringBuilder();
        foreach (var (name, value) in tags)
        {
            if (text.Length > 0)
            {
                text.Append(',');
            }

            text.Append(name).Append(separator).Append(value);
        }

        return text.ToString();
    }
}
