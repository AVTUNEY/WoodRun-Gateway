using System.Globalization;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class GrpcGoDuration
{
    public static string Format(long seconds)
    {
        if (seconds == 0)
        {
            return "0s";
        }

        var sign = seconds < 0 ? "-" : "";
        var total = Math.Abs(seconds);
        var (hours, minutes, rest) = (total / 3600, total / 60 % 60, total % 60);
        if (hours > 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{sign}{hours}h{minutes}m{rest}s");
        }

        return minutes > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{sign}{minutes}m{rest}s")
            : string.Create(CultureInfo.InvariantCulture, $"{sign}{rest}s");
    }
}
