using System.Collections.Immutable;

namespace WoodRun.Configuration.Properties;

internal static class DynamicKeyNamespaces
{
    public static ImmutableArray<DynamicKeyNamespace> All { get; } =
    [
        DynamicKeyNamespace.Injected("nginx_main_directives", "nginx_main_"),
        DynamicKeyNamespace.Injected("nginx_events_directives", "nginx_events_"),
        DynamicKeyNamespace.Injected("nginx_http_directives", "nginx_http_", "upstream_keepalive", "upstream_keepalive_timeout", "upstream_keepalive_requests", "lua_ssl_protocols"),
        DynamicKeyNamespace.Injected("nginx_upstream_directives", "nginx_upstream_"),
        DynamicKeyNamespace.Injected("nginx_proxy_directives", "nginx_proxy_"),
        DynamicKeyNamespace.Injected("nginx_location_directives", "nginx_location_"),
        DynamicKeyNamespace.Injected("nginx_status_directives", "nginx_status_"),
        DynamicKeyNamespace.Injected("nginx_admin_directives", "nginx_admin_"),
        DynamicKeyNamespace.Injected("nginx_stream_directives", "nginx_stream_", "lua_ssl_protocols"),
        DynamicKeyNamespace.Injected("nginx_supstream_directives", "nginx_supstream_"),
        DynamicKeyNamespace.Injected("nginx_sproxy_directives", "nginx_sproxy_"),
        DynamicKeyNamespace.PrefixOnly("pluginserver_"),
        DynamicKeyNamespace.PrefixOnly("vault_"),
        DynamicKeyNamespace.Injected("nginx_wasm_wasmtime_directives", "nginx_wasm_wasmtime_"),
        DynamicKeyNamespace.Injected("nginx_wasm_v8_directives", "nginx_wasm_v8_"),
        DynamicKeyNamespace.Injected("nginx_wasm_wasmer_directives", "nginx_wasm_wasmer_"),
        DynamicKeyNamespace.Injected("nginx_wasm_main_shm_kv_directives", "nginx_wasm_shm_kv_"),
        DynamicKeyNamespace.Injected("nginx_wasm_main_directives", "nginx_wasm_"),
    ];
}
