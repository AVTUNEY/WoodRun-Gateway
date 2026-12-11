using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Benchmarks.Plugins;

internal static class PluginScenarios
{
    private const string JwtKey = "jwt-key";
    private const string JwtSecret = "jwt-secret-for-benchmarks";
    private const string LogFile = "/dev/null";
    private const string HmacSecret = "hmac-secret-for-benchmarks";
    private const string HmacDate = "Thu, 01 Jan 2026 00:00:00 GMT";
    private const string ConsumerId = "0b7a9c3e-5d1f-4e2a-8b6c-9d0e1f2a3b4c";
    private const string OAuth2Token = "benchmark-oauth2-access-token-0001";
    private const string WebhookSecret = "webhook-secret-for-benchmarks";
    private const string WebhookId = "msg_benchmark";
    private const string WebhookTimestamp = "1767225600";
    private const string WebhookBody = """{"type":"benchmark","data":{"id":1}}""";
    private const string TemplatedChatBody = """{"messages":"{template://assistant}","properties":{"question":"What is 1 + 1?"}}""";
    private const string PromptDecorator = """{"name":"ai-prompt-decorator","config":{"prompts":{"prepend":[{"role":"system","content":"Answer in one word."}],"append":[{"role":"user","content":"Be brief."}]}}}""";
    private const string PromptGuard = """{"name":"ai-prompt-guard","config":{"allow_patterns":[".*What is.*"],"deny_patterns":[".*password.*"]}}""";
    private const string PromptTemplate = """{"name":"ai-prompt-template","config":{"templates":[{"name":"assistant","template":"{\"messages\":[{\"role\":\"system\",\"content\":\"You are a helpful assistant.\"},{\"role\":\"user\",\"content\":\"{{question}}\"}]}"}]}}""";
    private const string ChatBody = """{"messages":[{"role":"system","content":"You are a helpful assistant."},{"role":"user","content":"What is 1 + 1?"}]}""";

    public static IReadOnlyList<string> Names { get; } =
    [
        "none", "correlation-id", "cors", "ip-restriction", "request-size-limiting", "request-transformer",
        "response-transformer", "key-auth", "basic-auth", "acl", "jwt", "hmac-auth", "rate-limiting", "proxy-cache",
        "prometheus", "http-log", "file-log", "opentelemetry", "opentelemetry-export", "request-termination", "redirect",
        "tcp-log", "udp-log", "syslog", "loggly", "statsd", "datadog", "zipkin", "ldap-auth", "session", "oauth2",
        "standard-webhooks", "bot-detection", "response-ratelimiting", "aws-lambda", "azure-functions", "grpc-gateway", "grpc-web",
        "ai-proxy", "ai-prompt-decorator", "ai-prompt-guard", "ai-prompt-template",
    ];

    public static PluginScenario For(string name, int upstreamPort, int logPort = 0, int udpLogPort = 0, int ldapPort = 0, BenchmarkGrpcUpstream? grpc = null) => name switch
    {
        "none" => new("", []),
        "correlation-id" => new("""{"name":"correlation-id","config":{"echo_downstream":true}}""", []),
        "cors" => new("""{"name":"cors","config":{"origins":["http://example.test"]}}""", [new("Origin", "http://example.test")]),
        "ip-restriction" => new("""{"name":"ip-restriction","config":{"allow":["127.0.0.0/8"]}}""", []),
        "request-size-limiting" => new("""{"name":"request-size-limiting","config":{"allowed_payload_size":10}}""", []),
        "request-transformer" => new("""{"name":"request-transformer","config":{"add":{"headers":["x-added:1"]},"remove":{"headers":["x-removed"]}}}""", [new("x-removed", "1")]),
        "response-transformer" => new("""{"name":"response-transformer","config":{"add":{"headers":["x-added:1"]}}}""", []),
        "key-auth" => new("""{"name":"key-auth"}""", [new("apikey", "bob-key")]),
        "basic-auth" => new("""{"name":"basic-auth"}""", [new("Authorization", "Basic Ym9iOnNlY3JldA==")]),
        "acl" => new("""{"name":"key-auth"},{"name":"acl","config":{"allow":["gold"]}}""", [new("apikey", "bob-key")]),
        "jwt" => new("""{"name":"jwt"}""", [new("Authorization", string.Concat("Bearer ", JwtToken()))]),
        "hmac-auth" => new("""{"name":"hmac-auth","config":{"clock_skew":1000000000}}""", [new("Date", HmacDate), new("Authorization", HmacAuthorization())]),
        "rate-limiting" => new("""{"name":"rate-limiting","config":{"second":1000000000,"policy":"local"}}""", []),
        "proxy-cache" => new("""{"name":"proxy-cache","config":{"strategy":"memory","content_type":["application/json"]}}""", []),
        "prometheus" => new("""{"name":"prometheus","config":{"status_code_metrics":true,"latency_metrics":true,"bandwidth_metrics":true}}""", []),
        "http-log" => new(string.Concat("""{"name":"http-log","config":{"http_endpoint":"http://127.0.0.1:""", upstreamPort.ToString(System.Globalization.CultureInfo.InvariantCulture), """/log","queue":{"max_batch_size":1000}}}"""), []),
        "file-log" => new($$$"""{"name":"file-log","config":{"path":"{{{LogFile}}}"}}""", []),
        "opentelemetry" => new("""{"name":"opentelemetry","config":{"traces_endpoint":"http://127.0.0.1:4318/v1/traces"}}""", [new("traceparent", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01")]),
        "opentelemetry-export" => new($$$$"""{"name":"opentelemetry","config":{"traces_endpoint":"http://127.0.0.1:{{{{upstreamPort}}}}/v1/traces","sampling_rate":1,"queue":{"max_batch_size":200}}}""", [new("traceparent", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01")], Instrumentations: "all"),
        "request-termination" => new("""{"name":"request-termination","config":{"status_code":200,"message":"ok"}}""", []),
        "redirect" => new("""{"name":"redirect","config":{"location":"http://example.test/"}}""", []),
        _ => Extended(name, upstreamPort, logPort, udpLogPort, ldapPort, grpc),
    };

    private static PluginScenario Extended(string name, int upstreamPort, int logPort, int udpLogPort, int ldapPort, BenchmarkGrpcUpstream? grpc) => name switch
    {
        "tcp-log" => new($$$"""{"name":"tcp-log","config":{"host":"127.0.0.1","port":{{{logPort}}}}}""", []),
        "udp-log" => new($$$"""{"name":"udp-log","config":{"host":"127.0.0.1","port":{{{udpLogPort}}}}}""", []),
        "syslog" => new("""{"name":"syslog","config":{"log_level":"err"}}""", []),
        "loggly" => new($$$"""{"name":"loggly","config":{"host":"127.0.0.1","port":{{{udpLogPort}}},"key":"benchmark"}}""", []),
        "statsd" => new($$$"""{"name":"statsd","config":{"host":"127.0.0.1","port":{{{udpLogPort}}}}}""", []),
        "datadog" => new($$$"""{"name":"datadog","config":{"host":"127.0.0.1","port":{{{udpLogPort}}}}}""", []),
        "zipkin" => new(string.Concat("""{"name":"zipkin","config":{"sample_ratio":1,"http_endpoint":"http://127.0.0.1:""", upstreamPort.ToString(System.Globalization.CultureInfo.InvariantCulture), """/zipkin","queue":{"max_batch_size":1000}}}"""), []),
        "ldap-auth" => new($$$"""{"name":"ldap-auth","config":{"ldap_host":"127.0.0.1","ldap_port":{{{ldapPort}}},"base_dn":"dc=example,dc=test","attribute":"cn"}}""", [new("Authorization", "ldap Ym9iOnNlY3JldA==")]),
        "session" => new(SessionBenchmarkCookie.Plugin, [new("Cookie", SessionBenchmarkCookie.Issue(ConsumerId))]),
        "oauth2" => new("""{"name":"oauth2","config":{"enable_authorization_code":true,"global_credentials":true,"provision_key":"benchmark"}}""", [new("Authorization", string.Concat("Bearer ", OAuth2Token))]),
        "standard-webhooks" => new($$$"""{"name":"standard-webhooks","config":{"secret_v1":"{{{WebhookSecret}}}","tolerance_second":4000000000}}""", [new("webhook-id", WebhookId), new("webhook-timestamp", WebhookTimestamp), new("webhook-signature", WebhookSignature())]) { Body = System.Text.Encoding.UTF8.GetBytes(WebhookBody), ContentType = "application/json" },
        "bot-detection" => new("""{"name":"bot-detection","config":{"deny":["^BadClient"]}}""", [new("User-Agent", "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36")]),
        "response-ratelimiting" => new("""{"name":"response-ratelimiting","config":{"policy":"local","limits":{"video":{"second":1000000000,"minute":1000000000}}}}""", []),
        "aws-lambda" => new($$$"""{"name":"aws-lambda","config":{"host":"127.0.0.1","port":{{{upstreamPort}}},"disable_https":true,"aws_key":"benchmark","aws_secret":"benchmark","aws_region":"us-east-1","function_name":"benchmark"}}""", []),
        "azure-functions" => new($$$"""{"name":"azure-functions","config":{"https":false,"appname":"127.0.0","hostdomain":"1:{{{upstreamPort}}}#","functionname":"benchmark"}}""", []),
        "grpc-gateway" => GrpcScenario("grpc-gateway", grpc!),
        "grpc-web" => GrpcScenario("grpc-web", grpc!) with
        {
            Path = BenchmarkGrpcProto.MethodPath,
            Body = BenchmarkGrpcProto.PingRequestText,
            ContentType = "application/grpc-web-text",
        },
        "ai-proxy" => AiScenario(AiProxy(upstreamPort), ChatBody),
        "ai-prompt-decorator" => AiScenario(string.Concat(PromptDecorator, ",", AiProxy(upstreamPort)), ChatBody),
        "ai-prompt-guard" => AiScenario(string.Concat(PromptGuard, ",", AiProxy(upstreamPort)), ChatBody),
        "ai-prompt-template" => AiScenario(string.Concat(PromptTemplate, ",", AiProxy(upstreamPort)), TemplatedChatBody),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };

    public static string Config(PluginScenario scenario, int upstreamPort) => $$"""
        {"_format_version":"3.0",
         "consumers":[{"id":"{{ConsumerId}}","username":"bob",
           "keyauth_credentials":[{"key":"bob-key"}],
           "basicauth_credentials":[{"username":"bob","password":"secret"}],
           "jwt_secrets":[{"key":"{{JwtKey}}","secret":"{{JwtSecret}}"}],
           "hmacauth_credentials":[{"username":"bob","secret":"{{HmacSecret}}"}],
           "acls":[{"group":"gold"}],
           "oauth2_credentials":[{"name":"benchmark","client_id":"benchmark-client","redirect_uris":["http://example.test/"],
             "oauth2_tokens":[{"access_token":"{{OAuth2Token}}","expires_in":0}]}]}],
         "services":[{"name":"s","url":"{{scenario.ServiceUrl ?? $"http://127.0.0.1:{upstreamPort}"}}","routes":[{"name":"r","paths":["/"],"plugins":[{{scenario.Plugins}}]}]}]}
        """;

    private static string AiProxy(int upstreamPort) =>
        string.Concat("""{"name":"ai-proxy","config":{"route_type":"llm/v1/chat","auth":{"header_name":"Authorization","header_value":"Bearer benchmark"},"model":{"name":"gpt-4","provider":"openai","options":{"upstream_url":"http://127.0.0.1:""", upstreamPort.ToString(System.Globalization.CultureInfo.InvariantCulture), BenchmarkUpstream.ChatPath, "\"}}}}");

    private static PluginScenario AiScenario(string plugins, string body) =>
        new(plugins, []) { Body = Encoding.UTF8.GetBytes(body), ContentType = "application/json" };

    private static PluginScenario GrpcScenario(string name, BenchmarkGrpcUpstream grpc) => new(
        $$$"""{"name":"{{{name}}}","config":{"proto":"{{{grpc.ProtoPath}}}"}}""",
        [],
        $"grpc://127.0.0.1:{grpc.Port}");

    private static string JwtToken()
    {
        var header = Base64Url("""{"alg":"HS256","typ":"JWT"}""");
        var payload = Base64Url($$"""{"iss":"{{JwtKey}}"}""");
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(JwtSecret), Encoding.UTF8.GetBytes(string.Concat(header, ".", payload)));
        return string.Concat(header, ".", payload, ".", Base64Url(signature));
    }

    private static string HmacAuthorization()
    {
        var signingString = string.Concat("date: ", HmacDate, "\nGET / HTTP/1.1");
        var signature = Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(HmacSecret), Encoding.UTF8.GetBytes(signingString)));
        return string.Concat("hmac username=\"bob\",algorithm=\"hmac-sha256\",headers=\"date request-line\",signature=\"", signature, "\"");
    }

    private static string WebhookSignature()
    {
        var signed = string.Concat(WebhookId, ".", WebhookTimestamp, ".", WebhookBody);
        return string.Concat("v1,", Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookSecret), Encoding.UTF8.GetBytes(signed))));
    }

    private static string Base64Url(string text) => Base64Url(Encoding.UTF8.GetBytes(text));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
