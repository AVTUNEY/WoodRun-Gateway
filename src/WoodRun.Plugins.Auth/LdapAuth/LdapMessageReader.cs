namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapMessageReader
{
    private const int PrefixLength = 2;
    private const int LongFormThreshold = 128;
    private const int ByteBase = 256;
    private const string TooLarge = "LDAP message is too large";

    public static async Task<byte[]> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var prefix = new byte[PrefixLength];
        await stream.ReadExactlyAsync(prefix, cancellationToken);
        long length = prefix[1];
        if (length > LongFormThreshold)
        {
            length = await ReadLongLengthAsync(stream, (int)length - LongFormThreshold, cancellationToken);
        }

        if (length > Array.MaxLength)
        {
            throw new IOException(TooLarge);
        }

        var payload = new byte[length];
        await stream.ReadExactlyAsync(payload, cancellationToken);
        return payload;
    }

    private static async Task<long> ReadLongLengthAsync(Stream stream, int count, CancellationToken cancellationToken)
    {
        var single = new byte[1];
        var length = 0L;
        for (var index = 0; index < count; index++)
        {
            await stream.ReadExactlyAsync(single, cancellationToken);
            length = (length * ByteBase) + single[0];
            if (length > Array.MaxLength)
            {
                throw new IOException(TooLarge);
            }
        }

        return length;
    }
}
