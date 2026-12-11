using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record ClusterSettings
{
    public required string Role { get; init; }

    public string? ControlPlane { get; init; }

    public string? Certificate { get; init; }

    public string? CertificateKey { get; init; }

    public string? Mtls { get; init; }

    public string? CaCertificate { get; init; }

    public string? ServerName { get; init; }

    public double? DataPlanePurgeDelay { get; init; }

    public string? Ocsp { get; init; }

    public double? MaxPayload { get; init; }

    public bool UseProxy { get; init; }

    public required ImmutableArray<string> DataPlaneLabels { get; init; }

    public bool Rpc { get; init; }

    public bool RpcSync { get; init; }

    public bool Cjson { get; init; }

    public string? SslTunnel { get; init; }

    internal static ClusterSettings From(ConfigurationTable values) => new()
    {
        Role = values.GetString("role") ?? string.Empty,
        ControlPlane = values.GetString("cluster_control_plane"),
        Certificate = values.GetString("cluster_cert"),
        CertificateKey = values.GetString("cluster_cert_key"),
        Mtls = values.GetString("cluster_mtls"),
        CaCertificate = values.GetString("cluster_ca_cert"),
        ServerName = values.GetString("cluster_server_name"),
        DataPlanePurgeDelay = values.GetNumber("cluster_data_plane_purge_delay"),
        Ocsp = values.GetString("cluster_ocsp"),
        MaxPayload = values.GetNumber("cluster_max_payload"),
        UseProxy = values.GetBoolean("cluster_use_proxy"),
        DataPlaneLabels = values.GetList("cluster_dp_labels"),
        Rpc = values.GetBoolean("cluster_rpc"),
        RpcSync = values.GetBoolean("cluster_rpc_sync"),
        Cjson = values.GetBoolean("cluster_cjson"),
        SslTunnel = values.GetString("cluster_ssl_tunnel"),
    };
}
