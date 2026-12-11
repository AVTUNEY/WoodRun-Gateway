namespace WoodRun.Schema.Tests.Entities.Upstreams;

public sealed class UpstreamsHealthchecksAttributeTests
{
    private const string Seconds = "value should be between 0 and 65535";
    private const string PositiveInteger = "value should be between 1 and 2147483648";
    private const string ZeroInteger = "value should be between 0 and 255";
    private const string StatusCode = "value should be between 100 and 999";
    private const string Integer = "expected an integer";
    private const string Boolean = "expected a boolean";
    private const string Number = "expected a number";
    private const string Array = "expected an array";
    private const string Text = "expected a string";
    private const string Map = "expected a map";
    private const string LenMinDefault = "length must be at least 1";
    private const string InvalidHost = "invalid value: ";
    private const string InvalidHostPort = "must not have a port";
    private const string InvalidIp = "must not be an IP";
    private const string Threshold = "value should be between 0 and 100";

    private static readonly (string Healthchecks, string Message)[] _invalid =
    [
        ("""{"active": {"timeout": -1}}""", Seconds), ("""{"active": {"timeout": 1e+42}}""", Seconds),
        ("""{"active": {"concurrency": 0.5}}""", Integer), ("""{"active": {"concurrency": 0}}""", PositiveInteger),
        ("""{"active": {"concurrency": -10}}""", PositiveInteger), ("""{"active": {"http_path": ""}}""", LenMinDefault),
        ("""{"active": {"http_path": "ovo"}}""", "should start with: /"), ("""{"active": {"https_sni": "127.0.0.1"}}""", InvalidIp),
        ("""{"active": {"https_sni": "127.0.0.1:8080"}}""", InvalidIp), ("""{"active": {"https_sni": "/example"}}""", InvalidHost),
        ("""{"active": {"https_sni": ".example"}}""", InvalidHost), ("""{"active": {"https_sni": "example:"}}""", InvalidHost),
        ("""{"active": {"https_sni": "mock;bin"}}""", InvalidHost), ("""{"active": {"https_sni": "example.com/org"}}""", InvalidHost),
        ("""{"active": {"https_sni": "example-.org"}}""", InvalidHost), ("""{"active": {"https_sni": "example.org-"}}""", InvalidHost),
        ("""{"active": {"https_sni": "hello..example.com"}}""", InvalidHost), ("""{"active": {"https_sni": "hello-.example.com"}}""", InvalidHost),
        ("""{"active": {"https_sni": "example.com:1234"}}""", InvalidHostPort), ("""{"active": {"https_verify_certificate": "ovo"}}""", Boolean),
        ("""{"active": {"headers": 0}}""", Map), ("""{"active": {"headers": [0]}}""", Text), ("""{"active": {"headers": [""]}}""", Text),
        ("""{"active": {"headers": {"x-header": 123}}}""", Array), ("""{"active": {"healthy": {"interval": -1}}}""", Seconds),
        ("""{"active": {"healthy": {"interval": 1e+42}}}""", Seconds), ("""{"active": {"healthy": {"http_statuses": 404}}}""", Array),
        ("""{"active": {"healthy": {"http_statuses": ["ovo"]}}}""", Integer), ("""{"active": {"healthy": {"http_statuses": [-1]}}}""", StatusCode),
        ("""{"active": {"healthy": {"http_statuses": [99]}}}""", StatusCode), ("""{"active": {"healthy": {"http_statuses": [1000]}}}""", StatusCode),
        ("""{"active": {"healthy": {"http_statuses": [111.314]}}}""", Integer), ("""{"active": {"healthy": {"successes": 0.5}}}""", Integer),
        ("""{"active": {"unhealthy": {"timeouts": 1}}, "threshold": -1}""", Threshold),
        ("""{"active": {"unhealthy": {"timeouts": 1}}, "threshold": 101}""", Threshold),
        ("""{"active": {"unhealthy": {"timeouts": 1}}, "threshold": "50"}""", Number),
        ("""{"active": {"unhealthy": {"timeouts": 1}}, "threshold": true}""", Number),
        ("""{"active": {"healthy": {"successes": -1}}}""", ZeroInteger), ("""{"active": {"healthy": {"successes": 256}}}""", ZeroInteger),
        ("""{"active": {"unhealthy": {"interval": -1}}}""", Seconds), ("""{"active": {"unhealthy": {"interval": 1e+42}}}""", Seconds),
        ("""{"active": {"unhealthy": {"http_statuses": 404}}}""", Array), ("""{"active": {"unhealthy": {"http_statuses": ["ovo"]}}}""", Integer),
        ("""{"active": {"unhealthy": {"http_statuses": [-1]}}}""", StatusCode), ("""{"active": {"unhealthy": {"http_statuses": [99]}}}""", StatusCode),
        ("""{"active": {"unhealthy": {"http_statuses": [1000]}}}""", StatusCode), ("""{"active": {"unhealthy": {"tcp_failures": 0.5}}}""", Integer),
        ("""{"active": {"unhealthy": {"tcp_failures": 256}}}""", ZeroInteger), ("""{"active": {"unhealthy": {"tcp_failures": -1}}}""", ZeroInteger),
        ("""{"active": {"unhealthy": {"timeouts": 0.5}}}""", Integer), ("""{"active": {"unhealthy": {"timeouts": 256}}}""", ZeroInteger),
        ("""{"active": {"unhealthy": {"timeouts": -1}}}""", ZeroInteger), ("""{"active": {"unhealthy": {"http_failures": 0.5}}}""", Integer),
        ("""{"active": {"unhealthy": {"http_failures": -1}}}""", ZeroInteger), ("""{"active": {"unhealthy": {"http_failures": 256}}}""", ZeroInteger),
        ("""{"passive": {"healthy": {"http_statuses": 404}}}""", Array), ("""{"passive": {"healthy": {"http_statuses": ["ovo"]}}}""", Integer),
        ("""{"passive": {"healthy": {"http_statuses": [-1]}}}""", StatusCode), ("""{"passive": {"healthy": {"http_statuses": [99]}}}""", StatusCode),
        ("""{"passive": {"healthy": {"http_statuses": [1000]}}}""", StatusCode), ("""{"passive": {"healthy": {"successes": 0.5}}}""", Integer),
        ("""{"passive": {"healthy": {"successes": -1}}}""", ZeroInteger), ("""{"passive": {"unhealthy": {"http_statuses": 404}}}""", Array),
        ("""{"passive": {"unhealthy": {"http_statuses": ["ovo"]}}}""", Integer), ("""{"passive": {"unhealthy": {"http_statuses": [-1]}}}""", StatusCode),
        ("""{"passive": {"unhealthy": {"http_statuses": [99]}}}""", StatusCode), ("""{"passive": {"unhealthy": {"http_statuses": [1000]}}}""", StatusCode),
        ("""{"passive": {"unhealthy": {"tcp_failures": 0.5}}}""", Integer), ("""{"passive": {"unhealthy": {"tcp_failures": -1}}}""", ZeroInteger),
        ("""{"passive": {"unhealthy": {"tcp_failures": 256}}}""", ZeroInteger), ("""{"passive": {"unhealthy": {"timeouts": 0.5}}}""", Integer),
        ("""{"passive": {"unhealthy": {"timeouts": 256}}}""", ZeroInteger), ("""{"passive": {"unhealthy": {"timeouts": -1}}}""", ZeroInteger),
        ("""{"passive": {"unhealthy": {"http_failures": 0.5}}}""", Integer), ("""{"passive": {"unhealthy": {"http_failures": -1}}}""", ZeroInteger),
        ("""{"passive": {"unhealthy": {"http_failures": 256}}}""", ZeroInteger),
        ("""{"passive": {"unhealthy": {"timeouts": 1}}, "threshold": -1}""", Threshold),
        ("""{"passive": {"unhealthy": {"timeouts": 1}}, "threshold": 101}""", Threshold),
        ("""{"passive": {"unhealthy": {"timeouts": 1}}, "threshold": "50"}""", Number),
        ("""{"passive": {"unhealthy": {"timeouts": 1}}, "threshold": true}""", Number),
    ];

    private static readonly string[] _valid =
    [
        """{"active": {"timeout": 0.5}}""", """{"active": {"timeout": 1}}""", """{"active": {"concurrency": 2}}""",
        """{"active": {"http_path": "/"}}""", """{"active": {"http_path": "/test"}}""", """{"active": {"https_sni": "example.com"}}""",
        """{"active": {"https_sni": "example.test."}}""", """{"active": {"https_verify_certificate": false}}""",
        """{"active": {"healthy": {"interval": 0}}}""", """{"active": {"healthy": {"http_statuses": [200, 300]}}}""",
        """{"active": {"healthy": {"successes": 2}}}""", """{"active": {"healthy": {"successes": 255}}}""",
        """{"active": {"unhealthy": {"interval": 0}}}""", """{"active": {"unhealthy": {"http_statuses": [404]}}}""",
        """{"active": {"unhealthy": {"tcp_failures": 3}}}""", """{"active": {"unhealthy": {"tcp_failures": 255}}}""",
        """{"active": {"unhealthy": {"timeouts": 9}}}""", """{"active": {"unhealthy": {"timeouts": 255}}}""",
        """{"active": {"unhealthy": {"http_failures": 2}}}""", """{"active": {"unhealthy": {"http_failures": 2}}, "threshold": 0}""",
        """{"active": {"unhealthy": {"http_failures": 2}}, "threshold": 50.50}""", """{"active": {"unhealthy": {"http_failures": 2}}, "threshold": 100}""",
        """{"passive": {"healthy": {"http_statuses": [200, 201]}}}""", """{"passive": {"healthy": {"successes": 2}}}""",
        """{"passive": {"healthy": {"successes": 255}}}""", """{"passive": {"unhealthy": {"http_statuses": [400, 500]}}}""",
        """{"passive": {"unhealthy": {"tcp_failures": 8}}}""", """{"passive": {"unhealthy": {"tcp_failures": 255}}}""",
        """{"passive": {"unhealthy": {"timeouts": 1}}}""", """{"passive": {"unhealthy": {"timeouts": 255}}}""",
        """{"passive": {"unhealthy": {"http_failures": 2}}}""", """{"passive": {"unhealthy": {"http_failures": 255}}}""",
        """{"passive": {"unhealthy": {"http_failures": 2}}, "threshold": 0}""",
        """{"passive": {"unhealthy": {"http_failures": 2}}, "threshold": 50.50}""",
        """{"passive": {"unhealthy": {"http_failures": 2}}, "threshold": 100}""",
    ];

    [Fact(DisplayName = "rejects invalid configurations")]
    public void Rejects_invalid_configurations()
    {
        var upstreams = UpstreamsFixture.Create();
        foreach (var (healthchecks, message) in _invalid)
        {
            var result = upstreams.Validate(Upstream(healthchecks));
            ErrorAssert.Invalid(result);
            Assert.Contains(message, FirstLeaf(result.Errors!), StringComparison.Ordinal);
        }
    }

    [Fact(DisplayName = "accepts inputs with the correct values")]
    public void Accepts_inputs_with_the_correct_values()
    {
        var upstreams = UpstreamsFixture.Create();
        foreach (var healthchecks in _valid)
        {
            ErrorAssert.Valid(upstreams.Validate(Upstream(healthchecks)));
        }
    }

    private static JsonObject Upstream(string healthchecks) => new() { ["name"] = "x", ["healthchecks"] = JsonNode.Parse(healthchecks) };

    private static string FirstLeaf(ErrorTree errors)
    {
        ErrorValue current = errors;
        while (current is ErrorTree { IsEmpty: false } tree)
        {
            current = tree.Entries[0].Value;
        }

        return (current as ErrorMessage)?.Text ?? "";
    }
}
