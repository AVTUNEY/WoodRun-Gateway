using System.Collections.Frozen;

namespace WoodRun.Configuration.Properties;

internal static class PropertyDefinitions
{
    private static readonly FrozenDictionary<string, PropertyDefinition> _definitions = Build();

    public static IEnumerable<KeyValuePair<string, PropertyDefinition>> All => _definitions;

    public static PropertyDefinition For(string key) =>
        _definitions.TryGetValue(key, out var definition) ? definition : PropertyDefinition.Untyped;

    private static FrozenDictionary<string, PropertyDefinition> Build()
    {
        var definitions = new Dictionary<string, PropertyDefinition>(StringComparer.Ordinal);
        foreach (var group in new[] { ListenerAndCertificateProperties(), ProxyProperties(), DatabaseProperties(), DnsProperties(), RuntimeProperties(), TlsProperties(), ClusterProperties(), MiscellaneousProperties() })
        {
            foreach (var (key, definition) in group)
            {
                definitions[key] = definition;
            }
        }

        return definitions.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static PropertyDefinition Array() => new(PropertyKind.Array);

    private static PropertyDefinition Number() => new(PropertyKind.Number);

    private static PropertyDefinition Boolean() => new(PropertyKind.Boolean);

    private static PropertyDefinition NginxBoolean() => new(PropertyKind.NginxBoolean);

    private static PropertyDefinition String() => new(PropertyKind.String);

    private static PropertyDefinition OneOf(params string[] values) => new(PropertyKind.Untyped) { AllowedValues = [.. values] };

    private static Dictionary<string, PropertyDefinition> ListenerAndCertificateProperties() => new()
    {
        ["port_maps"] = Array(),
        ["proxy_listen"] = Array(),
        ["admin_listen"] = Array(),
        ["admin_gui_listen"] = Array(),
        ["status_listen"] = Array(),
        ["stream_listen"] = Array(),
        ["cluster_listen"] = Array(),
        ["ssl_cert"] = Array(),
        ["ssl_cert_key"] = Array(),
        ["admin_ssl_cert"] = Array(),
        ["admin_ssl_cert_key"] = Array(),
        ["admin_gui_ssl_cert"] = Array(),
        ["admin_gui_ssl_cert_key"] = Array(),
        ["status_ssl_cert"] = Array(),
        ["status_ssl_cert_key"] = Array(),
    };

    private static Dictionary<string, PropertyDefinition> ProxyProperties() => new()
    {
        ["db_update_frequency"] = Number(),
        ["db_update_propagation"] = Number(),
        ["db_cache_ttl"] = Number(),
        ["db_cache_neg_ttl"] = Number(),
        ["db_resurrect_ttl"] = Number(),
        ["db_cache_warmup_entities"] = Array(),
        ["nginx_user"] = String() with { AliasOf = "nginx_main_user" },
        ["nginx_daemon"] = NginxBoolean() with { AliasOf = "nginx_main_daemon" },
        ["nginx_worker_processes"] = String() with { AliasOf = "nginx_main_worker_processes" },
        ["nginx_wasm_main_shm_kv"] = String(),
        ["worker_events_max_payload"] = Number(),
        ["upstream_keepalive_pool_size"] = Number(),
        ["upstream_keepalive_max_requests"] = Number(),
        ["upstream_keepalive_idle_timeout"] = Number(),
        ["allow_debug_header"] = Boolean(),
        ["headers"] = Array(),
        ["headers_upstream"] = Array(),
        ["trusted_ips"] = Array(),
        ["real_ip_header"] = String() with { AliasOf = "nginx_proxy_real_ip_header" },
        ["real_ip_recursive"] = NginxBoolean() with { AliasOf = "nginx_proxy_real_ip_recursive" },
        ["error_default_type"] = OneOf("application/json", "application/xml", "text/html", "text/plain"),
    };

    private static Dictionary<string, PropertyDefinition> DatabaseProperties() => new()
    {
        ["database"] = OneOf("postgres", "cassandra", "off"),
        ["pg_port"] = Number(),
        ["pg_timeout"] = Number(),
        ["pg_password"] = String(),
        ["pg_ssl"] = Boolean(),
        ["pg_ssl_verify"] = Boolean(),
        ["pg_max_concurrent_queries"] = Number(),
        ["pg_semaphore_timeout"] = Number(),
        ["pg_keepalive_timeout"] = Number(),
        ["pg_pool_size"] = Number(),
        ["pg_backlog"] = Number(),
        ["_debug_pg_ttl_cleanup_interval"] = Number(),
        ["pg_ro_port"] = Number(),
        ["pg_ro_timeout"] = Number(),
        ["pg_ro_password"] = String(),
        ["pg_ro_ssl"] = Boolean(),
        ["pg_ro_ssl_verify"] = Boolean(),
        ["pg_ro_max_concurrent_queries"] = Number(),
        ["pg_ro_semaphore_timeout"] = Number(),
        ["pg_ro_keepalive_timeout"] = Number(),
        ["pg_ro_pool_size"] = Number(),
        ["pg_ro_backlog"] = Number(),
    };

    private static Dictionary<string, PropertyDefinition> DnsProperties() => new()
    {
        ["dns_resolver"] = Array(),
        ["dns_hostsfile"] = String(),
        ["dns_order"] = Array(),
        ["dns_valid_ttl"] = Number(),
        ["dns_stale_ttl"] = Number(),
        ["dns_cache_size"] = Number(),
        ["dns_not_found_ttl"] = Number(),
        ["dns_error_ttl"] = Number(),
        ["dns_no_sync"] = Boolean(),
        ["new_dns_client"] = Boolean(),
        ["resolver_address"] = Array(),
        ["resolver_hosts_file"] = String(),
        ["resolver_family"] = Array(),
        ["resolver_valid_ttl"] = Number(),
        ["resolver_stale_ttl"] = Number(),
        ["resolver_error_ttl"] = Number(),
        ["resolver_lru_cache_size"] = Number(),
    };

    private static Dictionary<string, PropertyDefinition> RuntimeProperties() => new()
    {
        ["dedicated_config_processing"] = Boolean(),
        ["worker_consistency"] = OneOf("strict", "eventual") with { IsDeprecated = true, DeprecatedValue = "strict" },
        ["router_flavor"] = OneOf("traditional", "traditional_compatible", "expressions"),
        ["worker_state_update_frequency"] = Number(),
        ["lua_max_req_headers"] = Number(),
        ["lua_max_resp_headers"] = Number(),
        ["lua_max_uri_args"] = Number(),
        ["lua_max_post_args"] = Number(),
        ["log_level"] = OneOf("debug", "info", "notice", "warn", "error", "crit", "alert", "emerg"),
        ["vaults"] = Array(),
        ["plugins"] = Array(),
        ["anonymous_reports"] = Boolean(),
        ["lua_ssl_trusted_certificate"] = Array(),
        ["lua_ssl_verify_depth"] = Number(),
        ["lua_ssl_protocols"] = String() with { Directives = ["nginx_http_lua_ssl_protocols", "nginx_stream_lua_ssl_protocols"] },
        ["lua_socket_pool_size"] = Number(),
    };

    private static Dictionary<string, PropertyDefinition> TlsProperties() => new()
    {
        ["ssl_protocols"] = String() with { Directives = ["nginx_http_ssl_protocols", "nginx_stream_ssl_protocols"] },
        ["ssl_prefer_server_ciphers"] = NginxBoolean() with { Directives = ["nginx_http_ssl_prefer_server_ciphers", "nginx_stream_ssl_prefer_server_ciphers"] },
        ["ssl_dhparam"] = String() with { Directives = ["nginx_http_ssl_dhparam", "nginx_stream_ssl_dhparam"] },
        ["ssl_session_tickets"] = NginxBoolean() with { Directives = ["nginx_http_ssl_session_tickets", "nginx_stream_ssl_session_tickets"] },
        ["ssl_session_timeout"] = String() with { Directives = ["nginx_http_ssl_session_timeout", "nginx_stream_ssl_session_timeout"] },
        ["ssl_session_cache_size"] = String(),
        ["client_ssl"] = Boolean(),
        ["proxy_access_log"] = String(),
        ["proxy_error_log"] = String(),
        ["proxy_stream_access_log"] = String(),
        ["proxy_stream_error_log"] = String(),
        ["admin_access_log"] = String(),
        ["admin_error_log"] = String(),
        ["admin_gui_access_log"] = String(),
        ["admin_gui_error_log"] = String(),
        ["status_access_log"] = String(),
        ["status_error_log"] = String(),
    };

    private static Dictionary<string, PropertyDefinition> ClusterProperties() => new()
    {
        ["role"] = OneOf("data_plane", "control_plane", "traditional"),
        ["cluster_control_plane"] = String(),
        ["cluster_cert"] = String(),
        ["cluster_cert_key"] = String(),
        ["cluster_mtls"] = OneOf("shared", "pki"),
        ["cluster_ca_cert"] = String(),
        ["cluster_server_name"] = String(),
        ["cluster_data_plane_purge_delay"] = Number(),
        ["cluster_ocsp"] = OneOf("on", "off", "optional"),
        ["cluster_max_payload"] = Number(),
        ["cluster_use_proxy"] = Boolean(),
        ["cluster_dp_labels"] = Array(),
        ["cluster_rpc"] = Boolean(),
        ["cluster_rpc_sync"] = Boolean(),
        ["cluster_cjson"] = Boolean(),
        ["kic"] = Boolean(),
        ["pluginserver_names"] = Array(),
        ["untrusted_lua"] = OneOf("on", "off", "sandbox"),
        ["untrusted_lua_sandbox_requires"] = Array(),
        ["untrusted_lua_sandbox_environment"] = Array(),
        ["lmdb_environment_path"] = String(),
        ["lmdb_map_size"] = String(),
    };

    private static Dictionary<string, PropertyDefinition> MiscellaneousProperties() => new()
    {
        ["opentelemetry_tracing"] = Array() with { AliasOf = "tracing_instrumentations", IsDeprecated = true, DeprecatedReplacement = "tracing_instrumentations" },
        ["tracing_instrumentations"] = Array(),
        ["opentelemetry_tracing_sampling_rate"] = Number() with { AliasOf = "tracing_sampling_rate", IsDeprecated = true, DeprecatedReplacement = "tracing_sampling_rate" },
        ["tracing_sampling_rate"] = Number(),
        ["proxy_server"] = String(),
        ["proxy_server_ssl_verify"] = Boolean(),
        ["wasm"] = Boolean(),
        ["wasm_filters_path"] = String(),
        ["wasm_filters"] = Array(),
        ["error_template_html"] = String(),
        ["error_template_json"] = String(),
        ["error_template_xml"] = String(),
        ["error_template_plain"] = String(),
        ["admin_gui_url"] = Array(),
        ["admin_gui_path"] = String(),
        ["admin_gui_api_url"] = String(),
        ["admin_gui_csp_header"] = Boolean(),
        ["request_debug"] = Boolean(),
        ["request_debug_token"] = String(),
    };
}
