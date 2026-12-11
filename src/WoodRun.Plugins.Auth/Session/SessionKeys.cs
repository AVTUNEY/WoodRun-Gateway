using System.Security.Cryptography;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionKeys(byte[] ikm)
{
    public const int KeySize = 32;
    public const int IvSize = 12;
    private const int KeyAndIvSize = KeySize + IvSize;
    private const int RememberIterations = 10000;
    private const int MaximumLabelSize = 16;

    private static readonly byte[] _authenticationLabel = "authentication:"u8.ToArray();
    private static readonly byte[] _encryptionLabel = "encryption:"u8.ToArray();

    private readonly byte[] _ikm = ikm;
    private readonly byte[] _prk = HKDF.Extract(HashAlgorithmName.SHA256, ikm, []);

    public static SessionKeys FromSecret(string secret) => new(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(secret)));

    public void Mac(ReadOnlySpan<byte> sid, ReadOnlySpan<byte> message, Span<byte> mac)
    {
        Span<byte> key = stackalloc byte[KeySize];
        Span<byte> info = stackalloc byte[MaximumLabelSize + SessionLayout.SidSize];
        HKDF.Expand(HashAlgorithmName.SHA256, _prk, key, Label(_authenticationLabel, sid, info));
        Span<byte> full = stackalloc byte[KeySize];
        HMACSHA256.HashData(key, message, full);
        full[..SessionLayout.MacSize].CopyTo(mac);
    }

    public void Encrypt(ReadOnlySpan<byte> sid, bool remember, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> aad, Span<byte> ciphertext, Span<byte> tag)
    {
        Span<byte> keyAndIv = stackalloc byte[KeyAndIvSize];
        DeriveEncryption(sid, remember, keyAndIv);
        using var aes = new AesGcm(keyAndIv[..KeySize], SessionLayout.TagSize);
        aes.Encrypt(keyAndIv[KeySize..], plaintext, ciphertext, tag, aad);
    }

    public bool TryDecrypt(ReadOnlySpan<byte> sid, bool remember, ReadOnlySpan<byte> ciphertext, ReadOnlySpan<byte> aad, ReadOnlySpan<byte> tag, Span<byte> plaintext)
    {
        Span<byte> keyAndIv = stackalloc byte[KeyAndIvSize];
        DeriveEncryption(sid, remember, keyAndIv);
        using var aes = new AesGcm(keyAndIv[..KeySize], SessionLayout.TagSize);
        try
        {
            aes.Decrypt(keyAndIv[KeySize..], ciphertext, tag, plaintext, aad);
            return true;
        }
        catch (AuthenticationTagMismatchException)
        {
            return false;
        }
    }

    private void DeriveEncryption(ReadOnlySpan<byte> sid, bool remember, Span<byte> keyAndIv)
    {
        Span<byte> info = stackalloc byte[MaximumLabelSize + SessionLayout.SidSize];
        var label = Label(_encryptionLabel, sid, info);
        if (remember)
        {
            Rfc2898DeriveBytes.Pbkdf2(_ikm, label, keyAndIv, RememberIterations, HashAlgorithmName.SHA256);
            return;
        }

        HKDF.Expand(HashAlgorithmName.SHA256, _prk, keyAndIv, label);
    }

    private static ReadOnlySpan<byte> Label(ReadOnlySpan<byte> usage, ReadOnlySpan<byte> sid, Span<byte> buffer)
    {
        usage.CopyTo(buffer);
        sid.CopyTo(buffer[usage.Length..]);
        return buffer[..(usage.Length + sid.Length)];
    }
}
