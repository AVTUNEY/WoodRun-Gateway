using System.Security.Cryptography;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class ZipkinIds
{
    private const int SpanIdBytes = 8;

    public static string TraceId(int byteCount) => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(byteCount));

    public static string SpanId() => TraceId(SpanIdBytes);

    public static string ToLength(string id, int length) =>
        id.Length < length ? id.PadLeft(length, '0') : id.Length > length ? id[^length..] : id;
}
