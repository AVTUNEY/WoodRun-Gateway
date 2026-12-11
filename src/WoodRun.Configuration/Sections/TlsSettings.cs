using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record TlsSettings
{
    public required string CipherSuite { get; init; }

    public string? Ciphers { get; init; }

    public string? Protocols { get; init; }

    public string? PreferServerCiphers { get; init; }

    public string? DhParam { get; init; }

    public string? SessionTickets { get; init; }

    public string? SessionTimeout { get; init; }

    public required CertificatePair Proxy { get; init; }

    public required CertificatePair Admin { get; init; }

    public required CertificatePair AdminGui { get; init; }

    public required CertificatePair Status { get; init; }

    public bool ClientSsl { get; init; }

    public string? ClientCertificate { get; init; }

    public string? ClientCertificateKey { get; init; }

    public required ImmutableArray<string> TrustedCertificates { get; init; }

    public string? TrustedCertificatesCombined { get; init; }

    public double? VerifyDepth { get; init; }

    public string? UpstreamProtocols { get; init; }

    internal static TlsSettings From(ConfigurationTable values) => new()
    {
        CipherSuite = values.GetString("ssl_cipher_suite") ?? string.Empty,
        Ciphers = values.GetString("ssl_ciphers"),
        Protocols = values.GetString("nginx_http_ssl_protocols"),
        PreferServerCiphers = values.GetString("nginx_http_ssl_prefer_server_ciphers"),
        DhParam = values.GetString("nginx_http_ssl_dhparam"),
        SessionTickets = values.GetString("ssl_session_tickets"),
        SessionTimeout = values.GetString("ssl_session_timeout"),
        Proxy = Pair(values, "ssl"),
        Admin = Pair(values, "admin_ssl"),
        AdminGui = Pair(values, "admin_gui_ssl"),
        Status = Pair(values, "status_ssl"),
        ClientSsl = values.GetBoolean("client_ssl"),
        ClientCertificate = values.GetString("client_ssl_cert"),
        ClientCertificateKey = values.GetString("client_ssl_cert_key"),
        TrustedCertificates = values.GetList("lua_ssl_trusted_certificate"),
        TrustedCertificatesCombined = values.GetString("lua_ssl_trusted_certificate_combined"),
        VerifyDepth = values.GetNumber("lua_ssl_verify_depth"),
        UpstreamProtocols = values.GetString("nginx_http_lua_ssl_protocols"),
    };

    private static CertificatePair Pair(ConfigurationTable values, string prefix) =>
        new(values.GetList(prefix + "_cert"), values.GetList(prefix + "_cert_key"));
}
