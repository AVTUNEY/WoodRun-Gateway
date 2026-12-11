namespace WoodRun.Declarative.Tests.Flatten;

internal static class ExpectedEntities
{
    private const string Service = """
        {"id":"UUID","created_at":1234567890,"updated_at":1234567890,"name":null,"protocol":"http","host":null,
         "path":null,"port":80,"connect_timeout":60000,"read_timeout":60000,"write_timeout":60000,"retries":5,
         "tags":null,"client_certificate":null,"tls_verify_depth":null,"tls_verify":null,"ca_certificates":null,"enabled":true}
        """;

    private const string Route = """
        {"tags":null,"created_at":1234567890,"destinations":null,"hosts":null,"headers":null,"id":"UUID","methods":null,
         "name":null,"paths":null,"preserve_host":false,"https_redirect_status_code":426,"protocols":["http","https"],
         "regex_priority":0,"service":null,"snis":null,"sources":null,"strip_path":true,"path_handling":"v0",
         "updated_at":1234567890,"request_buffering":true,"response_buffering":true}
        """;

    private const string Target = """
        {"created_at":1234567890,"updated_at":1234567890,"id":"UUID","tags":null,"target":null,"upstream":{"id":"UUID"},"weight":1}
        """;

    private const string Upstream = """
        {"algorithm":"round-robin","client_certificate":null,"created_at":1234567890,"updated_at":1234567890,
         "hash_fallback":"none","hash_fallback_header":null,"hash_on":"none","hash_on_cookie":null,"hash_on_cookie_path":"/",
         "hash_on_header":null,"hash_on_query_arg":null,"hash_fallback_query_arg":null,"hash_on_uri_capture":null,
         "hash_fallback_uri_capture":null,"use_srv_name":false,
         "healthchecks":{
           "active":{"concurrency":10,"healthy":{"http_statuses":[200,302],"interval":0,"successes":0},"http_path":"/",
             "https_sni":null,"https_verify_certificate":true,"headers":null,"timeout":1,"type":"http",
             "unhealthy":{"http_failures":0,"http_statuses":[429,404,500,501,502,503,504,505],"interval":0,"tcp_failures":0,"timeouts":0}},
           "passive":{"healthy":{"http_statuses":[200,201,202,203,204,205,206,207,208,226,300,301,302,303,304,305,306,307,308],"successes":0},
             "type":"http","unhealthy":{"http_failures":0,"http_statuses":[429,500,503],"tcp_failures":0,"timeouts":0}},
           "threshold":0},
         "host_header":null,"id":"UUID","name":null,"slots":10000,"tags":null}
        """;

    public static JsonObject ServiceWith(string overrides) => Merge(Service, overrides);

    public static JsonObject RouteWith(string overrides) => Merge(Route, overrides);

    public static JsonObject TargetWith(string overrides) => Merge(Target, overrides);

    public static JsonObject UpstreamWith(string overrides) => Merge(Upstream, overrides);

    public static string Entities(params (string Entity, JsonObject[] Items)[] sections)
    {
        var result = new JsonObject();
        foreach (var (entity, items) in sections)
        {
            result[entity] = new JsonArray([.. items]);
        }

        return result.ToJsonString();
    }

    private static JsonObject Merge(string defaults, string overrides)
    {
        var result = JsonNode.Parse(defaults)!.AsObject();
        foreach (var (key, value) in JsonNode.Parse(overrides)!.AsObject())
        {
            result[key] = value?.DeepClone();
        }

        return result;
    }
}
