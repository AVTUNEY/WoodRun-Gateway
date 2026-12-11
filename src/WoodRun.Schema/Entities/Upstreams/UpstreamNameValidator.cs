using WoodRun.Core.Tools;

namespace WoodRun.Schema.Entities.Upstreams;

internal static class UpstreamNameValidator
{
    private const string InvalidName = "Invalid name";
    private const string NamedPrefix = "Invalid name ('";
    private const string NamedSuffix = "')";
    private const string MustBeHostname = "; must be a valid hostname";
    private const string NoIpAddresses = "; no ip addresses allowed";
    private const string NoPort = "; no port allowed";

    public static string? FindError(string name)
    {
        var normalized = HostAddresses.Normalize(name).Host;
        if (normalized is null)
        {
            return Describe(name) + MustBeHostname;
        }

        if (normalized.Type != HostnameType.Name)
        {
            return Describe(name) + NoIpAddresses;
        }

        return normalized.Port is null ? null : Describe(name) + NoPort;
    }

    private static string Describe(string name) => Utf8Text.IsValid(name) ? NamedPrefix + name + NamedSuffix : InvalidName;
}
