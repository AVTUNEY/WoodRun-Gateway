using System.Collections.Frozen;

namespace WoodRun.Configuration.Properties;

internal static class IgnoredProperties
{
    private const string NginxReason = "nginx-specific";
    private const string UnsupportedReason = "not supported";
    private const string NginxPrefix = "nginx_";

    private static readonly FrozenSet<string> _nginxProperties = new[]
    {
        "lua_package_path", "lua_package_cpath", "lua_socket_pool_size", "untrusted_lua", "untrusted_lua_sandbox_requires",
        "untrusted_lua_sandbox_environment", "openresty_path", "worker_events_max_payload", "dedicated_config_processing",
        "client_body_buffer_size", "ssl_session_cache_size",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly string[] _unsupportedPrefixes = ["wasm", "pluginserver_"];

    public static string? WarningFor(string property)
    {
        if (property.StartsWith(NginxPrefix, StringComparison.Ordinal) || _nginxProperties.Contains(property))
        {
            return Warning(property, NginxReason);
        }

        return _unsupportedPrefixes.Any(prefix => property.StartsWith(prefix, StringComparison.Ordinal))
            ? Warning(property, UnsupportedReason)
            : null;
    }

    private static string Warning(string property, string reason) => $"ignored: {property} ({reason})";
}
