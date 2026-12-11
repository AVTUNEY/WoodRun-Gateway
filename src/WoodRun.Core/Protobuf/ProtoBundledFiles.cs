using System.Collections.Frozen;
using System.Reflection;

namespace WoodRun.Core.Protobuf;

internal static class ProtoBundledFiles
{
    private const string Prefix = "woodrun-proto/";

    private static readonly Assembly _assembly = typeof(ProtoBundledFiles).Assembly;

    private static readonly FrozenDictionary<string, string> _resources = _assembly.GetManifestResourceNames()
        .Where(static name => name.StartsWith(Prefix, StringComparison.Ordinal))
        .ToFrozenDictionary(static name => name[Prefix.Length..].Replace('\\', '/'), static name => name, StringComparer.Ordinal);

    public static string? Read(string name)
    {
        if (!_resources.TryGetValue(name, out var resource) || _assembly.GetManifestResourceStream(resource) is not { } stream)
        {
            return null;
        }

        using (stream)
        using (var reader = new StreamReader(stream))
        {
            return reader.ReadToEnd();
        }
    }
}
