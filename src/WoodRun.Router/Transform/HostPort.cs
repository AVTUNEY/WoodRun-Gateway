using System.Globalization;

namespace WoodRun.Router.Transform;

public static class HostPort
{
    public static (string? Host, long? Port) Split(string? value)
    {
        if (value is null)
        {
            return (null, null);
        }

        var colon = value.IndexOf(':', StringComparison.Ordinal);
        if (colon < 0 || !long.TryParse(value[(colon + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port))
        {
            return (value, null);
        }

        return (value[..colon], port);
    }
}
