using WoodRun.Configuration.Files;

namespace WoodRun.Configuration.Building;

internal static class PrefixPaths
{
    private const string SslDirectory = "ssl";

    private static readonly (string Property, string[] Parts)[] _paths =
    [
        ("woodrun_env", [".woodrun_env"]),
        ("woodrun_process_secrets", [".woodrun_process_secrets"]),
        ("ssl_cert_csr_default", [SslDirectory, "woodrun-default.csr"]),
        ("ssl_cert_default", [SslDirectory, "woodrun-default.crt"]),
        ("ssl_cert_key_default", [SslDirectory, "woodrun-default.key"]),
        ("ssl_cert_default_ecdsa", [SslDirectory, "woodrun-default-ecdsa.crt"]),
        ("ssl_cert_key_default_ecdsa", [SslDirectory, "woodrun-default-ecdsa.key"]),
        ("client_ssl_cert_default", [SslDirectory, "woodrun-default.crt"]),
        ("client_ssl_cert_key_default", [SslDirectory, "woodrun-default.key"]),
        ("admin_ssl_cert_default", [SslDirectory, "admin-woodrun-default.crt"]),
        ("admin_ssl_cert_key_default", [SslDirectory, "admin-woodrun-default.key"]),
        ("admin_ssl_cert_default_ecdsa", [SslDirectory, "admin-woodrun-default-ecdsa.crt"]),
        ("admin_ssl_cert_key_default_ecdsa", [SslDirectory, "admin-woodrun-default-ecdsa.key"]),
        ("admin_gui_ssl_cert_default", [SslDirectory, "admin-gui-woodrun-default.crt"]),
        ("admin_gui_ssl_cert_key_default", [SslDirectory, "admin-gui-woodrun-default.key"]),
        ("admin_gui_ssl_cert_default_ecdsa", [SslDirectory, "admin-gui-woodrun-default-ecdsa.crt"]),
        ("admin_gui_ssl_cert_key_default_ecdsa", [SslDirectory, "admin-gui-woodrun-default-ecdsa.key"]),
        ("status_ssl_cert_default", [SslDirectory, "status-woodrun-default.crt"]),
        ("status_ssl_cert_key_default", [SslDirectory, "status-woodrun-default.key"]),
        ("status_ssl_cert_default_ecdsa", [SslDirectory, "status-woodrun-default-ecdsa.crt"]),
        ("status_ssl_cert_key_default_ecdsa", [SslDirectory, "status-woodrun-default-ecdsa.key"]),
    ];

    public static void Attach(ConfigurationTable values, string prefix)
    {
        foreach (var (property, parts) in _paths)
        {
            values.SetString(property, PathNormalizer.Join(prefix, parts));
        }
    }
}
