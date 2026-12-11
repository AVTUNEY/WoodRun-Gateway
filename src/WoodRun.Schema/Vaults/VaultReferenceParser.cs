using System.Globalization;
using WoodRun.Core.Tools;

namespace WoodRun.Schema.Vaults;

public static class VaultReferenceParser
{
    private const string Prefix = "{vault://";
    private const char End = '}';

    public static bool IsReference(string? value) =>
        value is not null && value.StartsWith(Prefix, StringComparison.Ordinal) && value.Length > Prefix.Length && value[^1] == End;

    public static (VaultReference? Reference, string? Error) Parse(string reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (!IsReference(reference))
        {
            return (null, $"not a reference [{reference}]");
        }

        if (SocketUrl.Parse(reference[1..^1]) is not { } url)
        {
            return (null, $"reference is not url ({SocketUrl.InvalidUrl}) [{reference}]");
        }

        if (url.Host is not { } name)
        {
            return (null, $"reference url is missing host [{reference}]");
        }

        if (url.Path is not { } path)
        {
            return (null, $"reference url is missing path [{reference}]");
        }

        var resource = path.Length > 1 ? path[1..] : "";
        if (resource.Length == 0)
        {
            return (null, $"reference url has empty path [{reference}]");
        }

        int? version = null;
        if (url.Fragment is { } fragment)
        {
            if (!int.TryParse(fragment, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                return (null, $"reference url has invalid version [{reference}]");
            }

            version = number;
        }

        return Split(reference, name, resource, url.Query, version);
    }

    private static (VaultReference? Reference, string? Error) Split(string reference, string name, string resource, string? query, int? version)
    {
        var parts = resource.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(static part => Unescape(Unescape(part))).ToList();
        if (parts.Count == 0)
        {
            return (null, $"reference url has invalid path [{reference}]");
        }

        var directory = resource.EndsWith('/');
        var (path, key) = parts.Count == 1 || directory ? (string.Join('/', parts), (string?)null) : (string.Join('/', parts[..^1]), parts[^1]);
        var config = string.IsNullOrEmpty(query) ? null : QueryArguments(query);
        return (new VaultReference(name, path, key, config, version), null);
    }

    private static Dictionary<string, string> QueryArguments(string query)
    {
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var name = Unescape(separator < 0 ? pair : pair[..separator]);
            arguments.TryAdd(name, separator < 0 ? "true" : Unescape(pair[(separator + 1)..]));
        }

        return arguments;
    }

    private static string Unescape(string text) => Uri.UnescapeDataString(text);
}
