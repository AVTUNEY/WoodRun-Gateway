using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace WoodRun.Clustering.Hashing;

public static class ConfigHash
{
    public const string Empty = "00000000000000000000000000000000";

    private static readonly string[] _separatelyHashed = ["routes", "services", "plugins", "upstreams", "targets"];

    public static ConfigHashes Calculate(JsonNode? config)
    {
        if (config is not JsonObject table)
        {
            var hash = Hash(config);
            return new ConfigHashes(hash, new Dictionary<string, string>(StringComparer.Ordinal) { ["config"] = hash });
        }

        var parts = _separatelyHashed.ToDictionary(static name => name, name => Hash(table[name]), StringComparer.Ordinal);
        var rest = new JsonObject(table.Where(static entry => !_separatelyHashed.Contains(entry.Key)).Select(static entry => KeyValuePair.Create(entry.Key, entry.Value?.DeepClone())));
        var restHash = Hash(rest);
        var combined = Md5Hex(System.Text.Encoding.ASCII.GetBytes(string.Concat(_separatelyHashed.Select(name => parts[name])) + restHash));
        var hashes = new Dictionary<string, string>(parts, StringComparer.Ordinal) { ["config"] = combined };
        return new ConfigHashes(combined, hashes);
    }

    public static string Hash(JsonNode? value)
    {
        if (value is null)
        {
            return Empty;
        }

        var text = new SortedText();
        text.Append(value);
        return Md5Hex(text.ToArray());
    }

    [SuppressMessage("Security", "CA5351", Justification = "The configuration hash is an MD5 digest by contract; it detects changes and protects nothing.")]
    internal static string Md5Hex(byte[] bytes) => Convert.ToHexStringLower(MD5.HashData(bytes));
}
