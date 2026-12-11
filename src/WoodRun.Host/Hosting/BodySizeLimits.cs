using System.Globalization;
using WoodRun.Configuration;

namespace WoodRun.Host.Hosting;

internal static class BodySizeLimits
{
    public const string Proxy = "nginx_http_client_max_body_size";
    public const string Admin = "nginx_admin_client_max_body_size";

    private const long DefaultLimit = 1024 * 1024;

    public static long? Read(WoodRunConfiguration configuration, string name) =>
        configuration.Values.TryGetValue(name, out var value) ? Parse(value.ToDisplayString()) : DefaultLimit;

    public static long? Parse(string text)
    {
        var trimmed = text.Trim().ToLowerInvariant();
        var multiplier = trimmed switch
        {
            [.., 'k'] => 1024L,
            [.., 'm'] => 1024L * 1024,
            [.., 'g'] => 1024L * 1024 * 1024,
            _ => 1L,
        };
        var digits = multiplier == 1 ? trimmed : trimmed[..^1];
        if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var size))
        {
            return DefaultLimit;
        }

        return size == 0 ? null : size * multiplier;
    }
}
