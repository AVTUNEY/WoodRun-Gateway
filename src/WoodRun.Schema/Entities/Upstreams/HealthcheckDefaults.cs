namespace WoodRun.Schema.Entities.Upstreams;

internal static class HealthcheckDefaults
{
    public const string PassiveHealthyStatusesJson =
        "[200, 201, 202, 203, 204, 205, 206, 207, 208, 226, 300, 301, 302, 303, 304, 305, 306, 307, 308]";

    public const string ActiveHealthyJson = """{ "interval": 0, "http_statuses": [200, 302], "successes": 0 }""";

    public const string ActiveUnhealthyJson = """
        {
          "interval": 0,
          "http_statuses": [429, 404, 500, 501, 502, 503, 504, 505],
          "tcp_failures": 0,
          "timeouts": 0,
          "http_failures": 0
        }
        """;

    public const string ActiveJson = $$"""
        {
          "type": "http",
          "timeout": 1,
          "concurrency": 10,
          "http_path": "/",
          "https_verify_certificate": true,
          "healthy": {{ActiveHealthyJson}},
          "unhealthy": {{ActiveUnhealthyJson}}
        }
        """;

    public const string PassiveHealthyJson = $$"""{ "http_statuses": {{PassiveHealthyStatusesJson}}, "successes": 0 }""";

    public const string PassiveUnhealthyJson = """
        { "http_statuses": [429, 500, 503], "tcp_failures": 0, "timeouts": 0, "http_failures": 0 }
        """;

    public const string PassiveJson = $$"""
        { "type": "http", "healthy": {{PassiveHealthyJson}}, "unhealthy": {{PassiveUnhealthyJson}} }
        """;

    public const string Json = $$"""{ "active": {{ActiveJson}}, "passive": {{PassiveJson}} }""";
}
