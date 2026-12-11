namespace WoodRun.Pdk.Logging;

public static class OpenSslCipherNames
{
    private const string Prefix = "TLS_";
    private const string With = "_WITH_";
    private const string RsaKeyExchange = "RSA";

    public static string From(string ianaName)
    {
        ArgumentNullException.ThrowIfNull(ianaName);
        var separator = ianaName.IndexOf(With, StringComparison.Ordinal);
        if (!ianaName.StartsWith(Prefix, StringComparison.Ordinal) || separator < 0)
        {
            return ianaName;
        }

        var keyExchange = ianaName[Prefix.Length..separator];
        var cipher = Cipher(ianaName[(separator + With.Length)..]);
        return keyExchange == RsaKeyExchange ? cipher : keyExchange.Replace('_', '-') + "-" + cipher;
    }

    private static string Cipher(string name) => name switch
    {
        _ when name.StartsWith("CHACHA20_POLY1305", StringComparison.Ordinal) => "CHACHA20-POLY1305",
        _ when name.StartsWith("AES_", StringComparison.Ordinal) => Aes(name.Split('_')),
        _ => name.Replace('_', '-'),
    };

    private static string Aes(string[] parts)
    {
        var bits = "AES" + parts[1];
        var mode = parts[2];
        var mac = parts.Length > 3 ? parts[3] : "";
        return mode == "CBC" ? (mac.Length > 0 ? bits + "-" + mac : bits) : string.Join('-', parts.Skip(2).Prepend(bits));
    }
}
