namespace WoodRun.Proxy.Pipeline;

internal static class RequestIds
{
    private const int ByteCount = 16;

    public static string Next()
    {
        Span<byte> bytes = stackalloc byte[ByteCount];
        Random.Shared.NextBytes(bytes);
        return Convert.ToHexStringLower(bytes);
    }
}
