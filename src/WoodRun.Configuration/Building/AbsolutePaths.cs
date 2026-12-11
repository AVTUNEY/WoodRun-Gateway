using WoodRun.Configuration.Files;
using WoodRun.Configuration.Validation;

namespace WoodRun.Configuration.Building;

internal static class AbsolutePaths
{
    private const string CombinedBundleName = ".ca_combined";

    private static readonly string[] _listCertificatePrefixes = ["ssl", "admin_ssl", "admin_gui_ssl", "status_ssl"];
    private static readonly string[] _singleCertificatePrefixes = ["client_ssl", "cluster"];

    public static string ResolvePrefix(ConfigurationTable values, IConfigurationFileSystem fileSystem)
    {
        var prefix = fileSystem.GetAbsolutePath(values.GetString("prefix") ?? string.Empty);
        values.SetString("prefix", prefix);
        return prefix;
    }

    public static void ResolveTrustedCertificates(ConfigurationTable values, IConfigurationFileSystem fileSystem, string prefix)
    {
        var trusted = values.GetList(TrustedCertificateCheck.Property);
        if (trusted.IsEmpty)
        {
            return;
        }

        values.SetList(TrustedCertificateCheck.Property, trusted.Select(path => Resolve(fileSystem, path)));
        values.SetString("lua_ssl_trusted_certificate_combined", fileSystem.GetAbsolutePath(PathNormalizer.Join(prefix, CombinedBundleName)));
    }

    public static void ResolveCertificates(ConfigurationTable values, IConfigurationFileSystem fileSystem)
    {
        foreach (var prefix in _listCertificatePrefixes)
        {
            var certificate = prefix + "_cert";
            var key = prefix + "_cert_key";
            if (values[certificate] is not null && values[key] is not null)
            {
                values.SetList(certificate, values.GetList(certificate).Select(path => Resolve(fileSystem, path)));
                values.SetList(key, values.GetList(key).Select(path => Resolve(fileSystem, path)));
            }
        }

        foreach (var prefix in _singleCertificatePrefixes)
        {
            if (values.GetString(prefix + "_cert") is { } certificate && values.GetString(prefix + "_cert_key") is { } key)
            {
                values.SetString(prefix + "_cert", Resolve(fileSystem, certificate));
                values.SetString(prefix + "_cert_key", Resolve(fileSystem, key));
            }
        }

        if (values.GetString("cluster_ca_cert") is { } ca)
        {
            values.SetString("cluster_ca_cert", Resolve(fileSystem, ca));
        }
    }

    private static string Resolve(IConfigurationFileSystem fileSystem, string path) =>
        fileSystem.Exists(path) ? fileSystem.GetAbsolutePath(path) : path;
}
