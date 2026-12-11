using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapAuthCacheKey
{
    public const int Length = 80;

    private const byte Separator = (byte)':';
    private const string Prefix = "ldap_auth_cache:";

    private readonly byte[] _configured;

    public LdapAuthCacheKey(LdapAuthConfig config)
    {
        var host = LdapAsciiText.Lower(config.LdapHost);
        var port = unchecked((ulong)config.LdapPort).ToString(CultureInfo.InvariantCulture);
        var ttl = unchecked((ulong)(long)config.CacheTtl).ToString(CultureInfo.InvariantCulture);
        _configured = Encoding.UTF8.GetBytes(string.Join(':', host, port, config.BaseDn, config.Attribute, ttl, ""));
    }

    public void Write(ReadOnlySpan<byte> username, ReadOnlySpan<byte> password, Span<char> destination)
    {
        var size = _configured.Length + username.Length + 1 + password.Length;
        var buffer = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            _configured.CopyTo(buffer, 0);
            username.CopyTo(buffer.AsSpan(_configured.Length));
            buffer[_configured.Length + username.Length] = Separator;
            password.CopyTo(buffer.AsSpan(_configured.Length + username.Length + 1));
            Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
            SHA256.HashData(buffer.AsSpan(0, size), hash);
            Prefix.CopyTo(destination);
            Convert.TryToHexStringLower(hash, destination[Prefix.Length..], out _);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
