using System.Collections.Frozen;
using System.Collections.Immutable;
using WoodRun.Configuration.Building;
using WoodRun.Configuration.Validation;

namespace WoodRun.Configuration;

public sealed record ProxySettings
{
    public required ImmutableArray<string> Headers { get; init; }

    public required ImmutableArray<string> UpstreamHeaders { get; init; }

    public required EnabledHeaders EnabledHeaders { get; init; }

    public required ImmutableArray<string> TrustedIps { get; init; }

    public string? RealIpHeader { get; init; }

    public string? RealIpRecursive { get; init; }

    public string? ErrorDefaultType { get; init; }

    public string? ErrorTemplateHtml { get; init; }

    public string? ErrorTemplateJson { get; init; }

    public string? ErrorTemplateXml { get; init; }

    public string? ErrorTemplatePlain { get; init; }

    public bool AllowDebugHeader { get; init; }

    public double? UpstreamKeepalivePoolSize { get; init; }

    public double? UpstreamKeepaliveMaxRequests { get; init; }

    public double? UpstreamKeepaliveIdleTimeout { get; init; }

    public string? ProxyServer { get; init; }

    public bool ProxyServerSslVerify { get; init; }

    public required ImmutableArray<string> PortMaps { get; init; }

    public required FrozenDictionary<int, int> HostPorts { get; init; }

    internal static ProxySettings From(ConfigurationTable values) => new()
    {
        Headers = values.GetList("headers"),
        UpstreamHeaders = values.GetList("headers_upstream"),
        EnabledHeaders = EnabledHeaders.From(values.GetList("headers"), values.GetList("headers_upstream")),
        TrustedIps = values.GetList("trusted_ips"),
        RealIpHeader = values.GetString("real_ip_header"),
        RealIpRecursive = values.GetString("real_ip_recursive"),
        ErrorDefaultType = values.GetString("error_default_type"),
        ErrorTemplateHtml = values.GetString("error_template_html"),
        ErrorTemplateJson = values.GetString("error_template_json"),
        ErrorTemplateXml = values.GetString("error_template_xml"),
        ErrorTemplatePlain = values.GetString("error_template_plain"),
        AllowDebugHeader = values.GetBoolean("allow_debug_header"),
        UpstreamKeepalivePoolSize = values.GetNumber("upstream_keepalive_pool_size"),
        UpstreamKeepaliveMaxRequests = values.GetNumber("upstream_keepalive_max_requests"),
        UpstreamKeepaliveIdleTimeout = values.GetNumber("upstream_keepalive_idle_timeout"),
        ProxyServer = values.GetString(ProxyServerCheck.Property),
        ProxyServerSslVerify = values.GetBoolean("proxy_server_ssl_verify"),
        PortMaps = values.GetList(PortMapCheck.Property),
        HostPorts = HostPortsFrom(values.GetList(PortMapCheck.Property)),
    };

    private static FrozenDictionary<int, int> HostPortsFrom(ImmutableArray<string> portMaps)
    {
        var hostPorts = new Dictionary<int, int>();
        foreach (var portMap in portMaps)
        {
            if (PortMapCheck.ParseMapping(portMap) is { } mapping)
            {
                hostPorts[mapping.GatewayPort] = mapping.HostPort;
            }
        }

        return hostPorts.ToFrozenDictionary();
    }
}
