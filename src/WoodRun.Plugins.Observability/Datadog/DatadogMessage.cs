using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability.Datadog;

internal static class DatadogMessage
{
    private const double FullSampleRate = 1;

    public static string Create(string prefix, string stat, string delta, string kind, double? sampleRate, IReadOnlyList<string> tags)
    {
        var rate = sampleRate is { } value && value != FullSampleRate ? "|@" + LuaNumberText.Format(value) : "";
        var tagText = tags.Count > 0 ? "|#" + string.Join(',', tags) : "";
        return $"{prefix}.{stat}:{delta}|{kind}{rate}{tagText}";
    }
}
