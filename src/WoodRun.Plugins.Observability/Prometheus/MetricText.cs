using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Observability.Prometheus;

internal static partial class MetricText
{
    public static string BucketFormat(IReadOnlyList<double> buckets)
    {
        var maxOrder = 1;
        var maxPrecision = 1;
        foreach (var bucket in buckets)
        {
            var text = bucket.ToString("F6", CultureInfo.InvariantCulture).TrimEnd('0');
            var dot = text.IndexOf('.', StringComparison.Ordinal);
            maxOrder = Math.Max(maxOrder, dot);
            maxPrecision = Math.Max(maxPrecision, text.Length - dot - 1);
        }

        return (maxOrder + maxPrecision + 1).ToString(CultureInfo.InvariantCulture) + "." + maxPrecision.ToString(CultureInfo.InvariantCulture);
    }

    public static string Bucket(double bound, string format)
    {
        var parts = format.Split('.');
        var precision = int.Parse(parts[1], CultureInfo.InvariantCulture);
        return bound.ToString("F" + precision, CultureInfo.InvariantCulture).PadLeft(int.Parse(parts[0], CultureInfo.InvariantCulture), '0');
    }

    public static string Name(string name, IReadOnlyList<string> labels, IReadOnlyList<string> values, string? le = null)
    {
        if (labels.Count == 0 && le is null)
        {
            return name;
        }

        var output = new StringBuilder(name).Append('{');
        for (var index = 0; index < labels.Count; index++)
        {
            output.Append(index > 0 ? "," : "").Append(labels[index]).Append("=\"")
                .Append(values[index].Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)).Append('"');
        }

        if (le is not null)
        {
            output.Append(labels.Count > 0 ? "," : "").Append("le=\"").Append(le).Append('"');
        }

        return output.Append('}').ToString();
    }

    public static string ShortName(string key)
    {
        var labels = key.IndexOf('{', StringComparison.Ordinal);
        if (labels < 0)
        {
            return key;
        }

        var bucket = key.IndexOf("_bucket{", StringComparison.Ordinal);
        return bucket >= 0 && key.IndexOf("le=", labels + 1, StringComparison.Ordinal) >= 0 ? key[..bucket] : key[..labels];
    }

    public static string FixBucket(string key)
    {
        if (BucketLabel().Match(key) is not { Success: true } match)
        {
            return key;
        }

        var value = match.Groups[2].Value == "Inf" ? "+Inf" : LuaNumberText.Format(double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        return match.Groups[1].Value + value + match.Groups[3].Value;
    }

    public static string Value(double value) => LuaNumberText.Format(value);

    [GeneratedRegex("""(.*[,{]le=")(.*)(".*)""", RegexOptions.CultureInvariant)]
    private static partial Regex BucketLabel();
}
