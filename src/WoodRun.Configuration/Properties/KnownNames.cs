using System.Collections.Frozen;
using System.Collections.Immutable;

namespace WoodRun.Configuration.Properties;

internal static class KnownNames
{
    public const string SensitivePlaceholder = "******";

    public static ImmutableArray<string> DefaultConfigurationPaths { get; } = ["/etc/woodrun/woodrun.conf", "/etc/woodrun.conf"];

    public static FrozenSet<string> SensitiveProperties { get; } = new[]
    {
        "pg_password", "pg_ro_password", "proxy_server", "declarative_config_string", "cluster_cert_key", "ssl_cert_key",
        "client_ssl_cert_key", "admin_ssl_cert_key", "admin_gui_ssl_cert_key", "status_ssl_cert_key", "debug_ssl_cert_key",
    }.ToFrozenSet(StringComparer.Ordinal);

    public static ImmutableArray<string> BundledVaults { get; } = ["env"];

    public static ImmutableArray<string> BundledPlugins { get; } =
    [
        "jwt", "acl", "correlation-id", "cors", "oauth2", "tcp-log", "udp-log", "file-log", "http-log", "key-auth",
        "hmac-auth", "basic-auth", "ip-restriction", "request-transformer", "response-transformer",
        "request-size-limiting", "rate-limiting", "response-ratelimiting", "syslog", "loggly", "datadog", "ldap-auth",
        "statsd", "bot-detection", "aws-lambda", "request-termination", "prometheus", "proxy-cache", "session", "acme",
        "grpc-gateway", "grpc-web", "pre-function", "post-function", "azure-functions", "zipkin", "opentelemetry",
        "ai-proxy", "ai-prompt-decorator", "ai-prompt-template", "ai-prompt-guard", "ai-request-transformer",
        "ai-response-transformer", "standard-webhooks", "redirect",
    ];

    public static FrozenSet<string> TracingInstrumentations { get; } = new[]
    {
        "db_query", "router", "create_span", "balancer", "plugin_rewrite", "plugin_access", "plugin_header_filter",
        "http_client", "dns_query", "all", "off", "request",
    }.ToFrozenSet(StringComparer.Ordinal);

    public static ImmutableArray<string> SystemTrustedCertificatePaths { get; } =
    [
        "/etc/ssl/certs/ca-certificates.crt", "/etc/pki/tls/certs/ca-bundle.crt", "/etc/ssl/ca-bundle.pem",
        "/etc/pki/tls/cacert.pem", "/etc/pki/ca-trust/extracted/pem/tls-ca-bundle.pem", "/etc/ssl/cert.pem",
    ];

    public static FrozenSet<string> PredefinedDhGroups { get; } = new[]
    {
        "ffdhe2048", "ffdhe3072", "ffdhe4096", "ffdhe6144", "ffdhe8192", "modp_1536", "modp_2048", "modp_3072",
        "modp_4096", "modp_6144", "modp_8192", "dh_1024_160", "dh_2048_224", "dh_2048_256",
    }.ToFrozenSet(StringComparer.Ordinal);
}
