using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal static class LdapCacheKeys
{
    public static string For(string host, int port, string baseDn, string attribute, int cacheTtl, string username, string password)
    {
        var text = string.Create(CultureInfo.InvariantCulture, $"{host.ToLowerInvariant()}:{port}:{baseDn}:{attribute}:{cacheTtl}:{username}:{password}");
        return "ldap_auth_cache:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
