using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Clustering;

public static partial class VersionCompatibility
{
    public const string Normal = "normal";
    public const string VersionIncompatible = "woodrun_version_incompatible";
    public const string PluginSetIncompatible = "plugin_set_incompatible";
    public const string PluginVersionIncompatible = "plugin_version_incompatible";

    public static (string? Error, string Status) CheckVersion(string controlPlaneVersion, string? dataPlaneVersion)
    {
        var cp = MajorMinor(controlPlaneVersion);
        var dp = dataPlaneVersion is null ? null : MajorMinor(dataPlaneVersion);
        if (cp is not { } control)
        {
            return ($"data plane version {dataPlaneVersion} is incompatible with control plane version", VersionIncompatible);
        }

        if (dp is not { } data)
        {
            return ($"data plane version is incompatible with control plane version {controlPlaneVersion} ({control.Major}.x.y are accepted)", VersionIncompatible);
        }

        if (control.Major != data.Major)
        {
            return ($"data plane version {dataPlaneVersion} is incompatible with control plane version {controlPlaneVersion} ({control.Major}.x.y are accepted)", VersionIncompatible);
        }

        return control.Minor < data.Minor
            ? ($"data plane version {dataPlaneVersion} is incompatible with older control plane version {controlPlaneVersion}", VersionIncompatible)
            : (null, Normal);
    }

    public static (string? Error, string Status) CheckConfiguration(IReadOnlyDictionary<string, string> controlPlanePlugins, IReadOnlySet<string> configured, IReadOnlyDictionary<string, string> dataPlanePlugins)
    {
        foreach (var (name, version) in controlPlanePlugins.Where(plugin => configured.Contains(plugin.Key)))
        {
            if (!dataPlanePlugins.TryGetValue(name, out var dataPlaneVersion))
            {
                return ($"configured {name} plugin {version} is missing from data plane", PluginSetIncompatible);
            }

            if (MajorMinor(version) is { } cp && MajorMinor(dataPlaneVersion) is { } dp && (cp.Major != dp.Major || cp.Minor < dp.Minor))
            {
                return ($"configured data plane {name} plugin version {dataPlaneVersion} is different to control plane plugin version {version}", PluginVersionIncompatible);
            }
        }

        return (null, Normal);
    }

    private static (int Major, int Minor)? MajorMinor(string version)
    {
        var match = MajorMinorPattern().Match(version);
        return match.Success
            ? (int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture))
            : null;
    }

    [GeneratedRegex(@"^(\d+)\.(\d+)")]
    private static partial Regex MajorMinorPattern();
}
