using System.Text;

namespace WoodRun.Core.Tools;

public static class UriNormalizer
{
    private const string ReservedCharacters = "!*'();:@&=+$,/?%#[]";
    private const byte Dot = (byte)'.';
    private const byte Slash = (byte)'/';
    private const byte Percent = (byte)'%';
    private const int EncodedLength = 3;

    public static string Normalize(string uri, bool mergeSlashes)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (uri.Length == 0 || uri == "/" || IsAlreadyNormal(uri, mergeSlashes))
        {
            return uri;
        }

        var bytes = Encoding.UTF8.GetBytes(uri);
        if (bytes.Contains(Percent))
        {
            bytes = DecodeUnreserved(bytes);
        }

        var text = bytes.AsSpan();
        if (!text.Contains(Dot) && (!mergeSlashes || text.IndexOf("//"u8) < 0))
        {
            return Encoding.UTF8.GetString(bytes);
        }

        return Encoding.UTF8.GetString([.. DotSegments.Remove(bytes, mergeSlashes)]);
    }

    private static bool IsAlreadyNormal(string uri, bool mergeSlashes) =>
        !uri.Contains('%', StringComparison.Ordinal) && !uri.Contains('.', StringComparison.Ordinal)
        && (!mergeSlashes || !uri.Contains("//", StringComparison.Ordinal));

    private static byte[] DecodeUnreserved(byte[] bytes)
    {
        var output = new List<byte>(bytes.Length);
        for (var position = 0; position < bytes.Length; position++)
        {
            if (bytes[position] == Percent && position + 2 < bytes.Length
                && IsHex(bytes[position + 1]) && IsHex(bytes[position + 2]))
            {
                AppendDecoded(output, bytes[position + 1], bytes[position + 2]);
                position += EncodedLength - 1;
                continue;
            }

            output.Add(bytes[position]);
        }

        return [.. output];
    }

    private static void AppendDecoded(List<byte> output, byte high, byte low)
    {
        var value = (byte)((HexValue(high) << 4) | HexValue(low));
        if (ReservedCharacters.Contains((char)value, StringComparison.Ordinal))
        {
            output.Add(Percent);
            output.Add((byte)char.ToUpperInvariant((char)high));
            output.Add((byte)char.ToUpperInvariant((char)low));
            return;
        }

        output.Add(value);
    }

    private static bool IsHex(byte value) => char.IsAsciiHexDigit((char)value);

    private static int HexValue(byte value) => Convert.ToInt32(((char)value).ToString(), 16);

    private static class DotSegments
    {
        public static List<byte> Remove(byte[] uri, bool mergeSlashes)
        {
            var segments = new List<byte[]>();
            ReadOnlySpan<byte> rest = uri;
            while (rest.Length > 0)
            {
                rest = Step(rest, segments, mergeSlashes);
            }

            return [.. segments.SelectMany(static segment => segment)];
        }

        private static ReadOnlySpan<byte> Step(ReadOnlySpan<byte> uri, List<byte[]> segments, bool mergeSlashes)
        {
            if (uri.SequenceEqual("/."u8))
            {
                return "/"u8;
            }

            if (uri.SequenceEqual("/.."u8))
            {
                DropLast(segments);
                return "/"u8;
            }

            if (uri.SequenceEqual("."u8) || uri.SequenceEqual(".."u8))
            {
                return [];
            }

            if (uri.StartsWith("../"u8))
            {
                return uri[3..];
            }

            if (uri.StartsWith("./"u8) || uri.StartsWith("/./"u8))
            {
                return uri[2..];
            }

            return StepSlashes(uri, segments, mergeSlashes);
        }

        private static ReadOnlySpan<byte> StepSlashes(ReadOnlySpan<byte> uri, List<byte[]> segments, bool mergeSlashes)
        {
            if (uri.StartsWith("/../"u8))
            {
                DropLast(segments);
                return uri[3..];
            }

            if (mergeSlashes && uri.StartsWith("//"u8))
            {
                return uri[1..];
            }

            var next = uri.Length > 1 ? uri[1..].IndexOf(Slash) : -1;
            if (next < 0)
            {
                segments.Add(uri.ToArray());
                return [];
            }

            segments.Add(uri[..(next + 1)].ToArray());
            return uri[(next + 1)..];
        }

        private static void DropLast(List<byte[]> segments)
        {
            if (segments.Count > 0)
            {
                segments.RemoveAt(segments.Count - 1);
            }
        }
    }
}
