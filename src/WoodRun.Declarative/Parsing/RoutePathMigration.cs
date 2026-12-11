using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Core.Tools;
using WoodRun.Declarative.Lua;

namespace WoodRun.Declarative.Parsing;

internal static partial class RoutePathMigration
{
    public const string CurrentFormatVersion = "3.0";

    private const string FormatVersionField = "_format_version";
    private const string RegexPrefix = "~";
    private const string HexDigits = "0123456789ABCDEF";

    private static readonly HashSet<string> _migratedVersions = new(["1.1", "2.1"], StringComparer.Ordinal);

    private static readonly HashSet<byte> _reserved = [.. "!#$%&'()*+,/:;=?@[]"u8.ToArray()];

    private static readonly Dictionary<byte, string> _regexMeta = new()
    {
        [(byte)'.'] = "\\.",
        [(byte)'^'] = "\\^",
        [(byte)'-'] = "\\-",
        [(byte)'{'] = "\\{",
        [(byte)'}'] = "\\}",
        [(byte)'\\'] = "\\\\",
        [(byte)'|'] = "\\|",
    };

    public static void Apply(JsonObject config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (LuaText.AsString(config[FormatVersionField]) is not { } version || !_migratedVersions.Contains(version))
        {
            return;
        }

        MigrateRoutes(config["routes"]);
        foreach (var service in (config["services"] as JsonArray ?? []).OfType<JsonObject>())
        {
            MigrateRoutes(service["routes"]);
        }

        config[FormatVersionField] = CurrentFormatVersion;
    }

    public static string MigratePath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return PlainPath().IsMatch(path)
            ? UriNormalizer.Normalize(path, mergeSlashes: true)
            : RegexPrefix + NormalizeRegex(path);
    }

    private static void MigrateRoutes(JsonNode? routes)
    {
        var entries = routes switch
        {
            JsonArray array => array.ToList(),
            JsonObject table => [.. table.Select(static property => property.Value)],
            _ => [],
        };
        foreach (var paths in entries.OfType<JsonObject>().Select(static route => route["paths"]).OfType<JsonArray>())
        {
            for (var index = 0; index < paths.Count; index++)
            {
                if (LuaText.AsString(paths[index]) is { } path)
                {
                    paths[index] = MigratePath(path);
                }
            }
        }
    }

    private static string NormalizeRegex(string regex)
    {
        if (!regex.Contains('%', StringComparison.Ordinal))
        {
            return regex;
        }

        var bytes = Utf8Text.ToBytes(regex);
        var output = new List<byte>(bytes.Length);
        for (var position = 0; position < bytes.Length; position++)
        {
            if (bytes[position] == '%' && position + 2 < bytes.Length && IsHex(bytes[position + 1]) && IsHex(bytes[position + 2]))
            {
                DecodeTriplet(bytes, position, output);
                position += 2;
                continue;
            }

            output.Add(bytes[position]);
        }

        return Encoding.UTF8.GetString([.. output]);
    }

    private static void DecodeTriplet(byte[] bytes, int position, List<byte> output)
    {
        var value = (byte)((HexValue(bytes[position + 1]) << 4) | HexValue(bytes[position + 2]));
        if (_reserved.Contains(value))
        {
            output.Add((byte)'%');
            output.Add((byte)char.ToUpperInvariant((char)bytes[position + 1]));
            output.Add((byte)char.ToUpperInvariant((char)bytes[position + 2]));
        }
        else if (_regexMeta.TryGetValue(value, out var escaped))
        {
            output.AddRange(Encoding.ASCII.GetBytes(escaped));
        }
        else
        {
            output.Add(value);
        }
    }

    private static bool IsHex(byte value) => HexDigits.Contains(char.ToUpperInvariant((char)value), StringComparison.Ordinal);

    private static int HexValue(byte value) => HexDigits.IndexOf(char.ToUpperInvariant((char)value), StringComparison.Ordinal);

    [GeneratedRegex(@"\A[a-zA-Z0-9\.\-_~/%]*$")]
    private static partial Regex PlainPath();
}
