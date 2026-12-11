namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapAuthCredentials
{
    private const byte Separator = (byte)':';
    private const byte LineFeed = (byte)'\n';

    public static bool TrySplit(ReadOnlySpan<byte> decoded, out ReadOnlySpan<byte> username, out ReadOnlySpan<byte> password)
    {
        username = default;
        password = default;
        var subject = !decoded.IsEmpty && decoded[^1] == LineFeed ? decoded[..^1] : decoded;
        if (subject.Contains(LineFeed))
        {
            return false;
        }

        var separator = subject.IndexOf(Separator);
        if (separator < 0 || separator == subject.Length - 1)
        {
            return false;
        }

        username = subject[..separator];
        password = subject[(separator + 1)..];
        return true;
    }
}
