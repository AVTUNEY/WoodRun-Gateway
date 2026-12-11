using System.Security.Cryptography;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeAccountKeys
{
    private const string PrivateFromPublic = "could not load a private key from public key material";

    public static (string? Key, string? Error) Find(ConfigSnapshot snapshot, AcmeAccountKeyConfig config)
    {
        string? setId = null;
        if (config.KeySet is { } setName)
        {
            if (snapshot.KeySets.Items.FirstOrDefault(set => set.Name == setName) is not { } set)
            {
                return (null, "could not load keyset: key set " + setName + " not found");
            }

            setId = set.Id;
        }

        var key = snapshot.Keys.Items.FirstOrDefault(candidate => candidate.Kid == config.KeyId && candidate.Set?.Id == setId);
        return key is null ? (null, "could not load keys: key " + config.KeyId + " not found") : PrivateKey(key);
    }

    private static (string? Key, string? Error) PrivateKey(Key key)
    {
        if (key.Jwk is { } jwk)
        {
            using var loaded = AcmeKeys.Load(jwk);
            return loaded is RSA rsa && HasPrivateKey(rsa) ? (jwk, null) : (null, PrivateFromPublic);
        }

        if (key.Pem?.PrivateKey is not { } pem)
        {
            return (null, PrivateFromPublic);
        }

        using var parsed = AcmeKeys.Load(pem);
        if (parsed is null)
        {
            return (null, "could not load pkey. unable to parse key");
        }

        try
        {
            return (parsed.ExportPkcs8PrivateKeyPem(), null);
        }
        catch (CryptographicException)
        {
            return (null, PrivateFromPublic);
        }
    }

    private static bool HasPrivateKey(RSA rsa)
    {
        try
        {
            return rsa.ExportParameters(includePrivateParameters: true).D is not null;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
