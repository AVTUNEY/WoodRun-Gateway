namespace WoodRun.Plugins.Auth.LdapAuth;

internal readonly record struct LdapCacheLookup(bool HasCredentials, LdapAuthCacheEntry? Entry, string? Key, byte[]? Username, byte[]? Password)
{
    public static LdapCacheLookup Hit(LdapAuthCacheEntry entry) => new(true, entry, null, null, null);

    public static LdapCacheLookup Miss(string key, byte[] username, byte[] password) => new(true, null, key, username, password);
}
