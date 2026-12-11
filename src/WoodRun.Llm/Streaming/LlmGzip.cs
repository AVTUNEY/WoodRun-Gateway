using System.IO.Compression;

namespace WoodRun.Llm.Streaming;

public static class LlmGzip
{
    public static byte[] Inflate(ReadOnlySpan<byte> body)
    {
        using var input = new MemoryStream(body.ToArray());
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }

    public static byte[] Deflate(ReadOnlySpan<byte> body)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(body);
        }

        return output.ToArray();
    }

    public static bool TryInflate(ReadOnlySpan<byte> body, out byte[] inflated)
    {
        try
        {
            inflated = Inflate(body);
            return true;
        }
        catch (InvalidDataException)
        {
            inflated = [];
            return false;
        }
    }
}
