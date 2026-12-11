using WoodRun.Schema.Entities.Upstreams;
using WoodRun.Schema.Tests.Entities.Services;

namespace WoodRun.Schema.Tests.Entities.Upstreams;

public sealed class UpstreamsTests
{
    [Fact(DisplayName = "validates a valid load upstream")]
    public void Validates_a_valid_load_upstream() => ErrorAssert.Valid(UpstreamsFixture.InsertAndValidate("""
        {
          "id": "cbb297c0-a956-486d-ad1d-f9b42df9465a", "name": "my_service", "hash_on": "header", "hash_on_header": "X-Balance",
          "hash_fallback": "cookie", "hash_on_cookie": "a_cookie"
        }
        """));

    [Fact(DisplayName = "invalid name produces error")]
    public void Invalid_name_produces_error()
    {
        foreach (var name in new[] { "1234", "fafa fafa", "192.168.0.1", "myserver:8000" })
        {
            Assert.NotNull(UpstreamsFixture.InsertAndValidate($$"""{"name": "{{name}}"}""").Errors?["name"]);
        }
    }

    [Fact(DisplayName = "invalid hash_on_cookie produces error")]
    public void Invalid_hash_on_cookie_produces_error() =>
        Assert.NotNull(UpstreamsFixture.InsertAndValidate("""{"hash_on_cookie": "a cookie"}""").Errors?["hash_on_cookie"]);

    [Fact(DisplayName = "invalid healthchecks.active.timeout produces error")]
    public void Invalid_active_timeout() => AssertHealthcheckError("""{"active": {"timeout": -1}}""", "active", "timeout");

    [Fact(DisplayName = "invalid healthchecks.active.concurrency produces error")]
    public void Invalid_active_concurrency() => AssertHealthcheckError("""{"active": {"concurrency": -1}}""", "active", "concurrency");

    [Fact(DisplayName = "invalid healthchecks.active.headers produces error")]
    public void Invalid_active_headers() => AssertHealthcheckError("""{"active": {"headers": [114514]}}""", "active", "headers");

    [Fact(DisplayName = "invalid healthchecks.active.http_path produces error")]
    public void Invalid_active_http_path() => AssertHealthcheckError("""{"active": {"http_path": "potato"}}""", "active", "http_path");

    [Fact(DisplayName = "invalid healthchecks.active.healthy.interval produces error")]
    public void Invalid_active_healthy_interval() =>
        AssertHealthcheckError("""{"active": {"healthy": {"interval": -1}}}""", "active", "healthy", "interval");

    [Fact(DisplayName = "invalid healthchecks.active.healthy.successes produces error")]
    public void Invalid_active_healthy_successes() =>
        AssertHealthcheckError("""{"active": {"healthy": {"successes": -1}}}""", "active", "healthy", "successes");

    [Fact(DisplayName = "invalid healthchecks.active.healthy.http_statuses produces error")]
    public void Invalid_active_healthy_http_statuses() =>
        AssertHealthcheckError("""{"active": {"healthy": {"http_statuses": "potato"}}}""", "active", "healthy", "http_statuses");

    [Fact(DisplayName = "hash_on = 'header' makes hash_on_header required")]
    public void Hash_on_header_makes_hash_on_header_required() => AssertFieldError("""{"hash_on": "header"}""", "hash_on_header");

    [Fact(DisplayName = "hash_fallback = 'header' makes hash_fallback_header required")]
    public void Hash_fallback_header_makes_hash_fallback_header_required() =>
        AssertFieldError("""{"hash_fallback": "header"}""", "hash_fallback_header");

    [Fact(DisplayName = "hash_on = 'cookie' makes hash_on_cookie required")]
    public void Hash_on_cookie_makes_hash_on_cookie_required()
    {
        AssertFieldError("""{"hash_on": "cookie"}""", "hash_on_cookie");
        AssertFieldError("""{"hash_fallback": "cookie"}""", "hash_on_cookie");
    }

    [Fact(DisplayName = "hash_on = 'none' requires that hash_fallback is also none")]
    public void Hash_on_none_requires_none_fallback() => AssertFieldError("""{"hash_on": "none", "hash_fallback": "header"}""", "hash_fallback");

    [Fact(DisplayName = "hash_on = 'cookie' requires that hash_fallback is also none")]
    public void Hash_on_cookie_requires_none_fallback() =>
        AssertFieldError("""{"hash_on": "cookie", "hash_fallback": "header"}""", "hash_fallback");

    [Fact(DisplayName = "hash_on must be different from hash_fallback")]
    public void Hash_on_must_be_different_from_hash_fallback()
    {
        foreach (var hash in new[] { "consumer", "ip", "path" })
        {
            AssertFieldError($$"""{"hash_on": "{{hash}}", "hash_fallback": "{{hash}}"}""", "hash_fallback");
        }
    }

    [Fact(DisplayName = "hash_on = 'query_arg' makes hash_on_query_arg required")]
    public void Hash_on_query_arg_makes_hash_on_query_arg_required() => AssertFieldError("""{"hash_on": "query_arg"}""", "hash_on_query_arg");

    [Fact(DisplayName = "hash_fallback = 'query_arg' makes hash_fallback_query_arg required")]
    public void Hash_fallback_query_arg_makes_hash_fallback_query_arg_required() =>
        AssertFieldError("""{"hash_on": "ip", "hash_fallback": "query_arg"}""", "hash_fallback_query_arg");

    [Fact(DisplayName = "hash_on and hash_fallback must be different query args")]
    public void Hash_on_and_hash_fallback_must_be_different_query_args() => AssertEntityError(
        """{"hash_on": "query_arg", "hash_on_query_arg": "same", "hash_fallback": "query_arg", "hash_fallback_query_arg": "same"}""",
        "values of these fields must be distinct: 'hash_on_query_arg', 'hash_fallback_query_arg'");

    [Fact(DisplayName = "hash_on_query_arg and hash_fallback_query_arg must not be empty strings")]
    public void Query_args_must_not_be_empty_strings()
    {
        AssertFieldError("""{"name": "test", "hash_on": "query_arg", "hash_on_query_arg": ""}""", "hash_on_query_arg");
        AssertFieldError(
            """{"name": "test", "hash_on": "query_arg", "hash_on_query_arg": "ok", "hash_fallback": "query_arg", "hash_fallback_query_arg": ""}""",
            "hash_fallback_query_arg");
    }

    [Fact(DisplayName = "hash_on and hash_fallback must be different uri captures")]
    public void Hash_on_and_hash_fallback_must_be_different_uri_captures() => AssertEntityError(
        """{"hash_on": "uri_capture", "hash_on_uri_capture": "same", "hash_fallback": "uri_capture", "hash_fallback_uri_capture": "same"}""",
        "values of these fields must be distinct: 'hash_on_uri_capture', 'hash_fallback_uri_capture'");

    [Fact(DisplayName = "hash_on_uri_capture and hash_fallback_uri_capture must not be empty strings")]
    public void Uri_captures_must_not_be_empty_strings()
    {
        AssertFieldError("""{"name": "test", "hash_on": "uri_capture", "hash_on_uri_capture": ""}""", "hash_on_uri_capture");
        AssertFieldError(
            """{"name": "test", "hash_on": "uri_capture", "hash_on_uri_capture": "ok", "hash_fallback": "uri_capture", "hash_fallback_uri_capture": ""}""",
            "hash_fallback_uri_capture");
    }

    [Fact(DisplayName = "produces set use_srv_name flag")]
    public void Produces_set_use_srv_name_flag()
    {
        var upstreams = UpstreamsFixture.Create();
        var upstream = EntityTestSchemas.Insert(upstreams, """{"name": "www.example.com", "use_srv_name": true}""");

        ErrorAssert.Valid(upstreams.Validate(upstream));
        TestJson.Equal("\"www.example.com\"", upstream["name"]);
        TestJson.Equal("true", upstream["use_srv_name"]);
    }

    [Fact(DisplayName = "produces defaults")]
    public void Produces_defaults()
    {
        var upstreams = UpstreamsFixture.Create();
        var upstream = EntityTestSchemas.Insert(upstreams, """{"name": "www.example.com"}""");

        ErrorAssert.Valid(upstreams.Validate(upstream));
        Assert.Matches(ServicesTests.UuidShape(), (string)upstream["id"]!);
        TestJson.Equal("\"www.example.com\"", upstream["name"]);
        TestJson.Equal("\"none\"", upstream["hash_on"]);
        TestJson.Equal("\"none\"", upstream["hash_fallback"]);
        TestJson.Equal("\"/\"", upstream["hash_on_cookie_path"]);
        TestJson.Equal("10000", upstream["slots"]);
        TestJson.Equal("false", upstream["use_srv_name"]);
        TestJson.Equal(HealthcheckDefaults.Json, upstream["healthchecks"]);
    }

    private static void AssertHealthcheckError(string healthchecks, params string[] path)
    {
        var result = UpstreamsFixture.InsertAndValidate($$"""{"healthchecks": {{healthchecks}} }""");
        ErrorValue? current = result.Errors?.GetTree("healthchecks");
        foreach (var key in path)
        {
            current = (current as ErrorTree)?[key];
        }

        Assert.NotNull(current);
    }

    private static void AssertFieldError(string json, string field)
    {
        var result = UpstreamsFixture.InsertAndValidate(json);
        ErrorAssert.Invalid(result);
        Assert.NotNull(result.Errors![field]);
    }

    private static void AssertEntityError(string json, string message)
    {
        var result = UpstreamsFixture.InsertAndValidate(json);
        Assert.Equal([message], result.Errors!.EntityErrors);
    }
}
