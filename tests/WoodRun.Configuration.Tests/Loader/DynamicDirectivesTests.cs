using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class DynamicDirectivesTests
{
    private const string Http = "nginx_http_directives";
    private const string Stream = "nginx_stream_directives";
    private const string Proxy = "nginx_proxy_directives";
    private const string StreamProxy = "nginx_sproxy_directives";
    private const string Admin = "nginx_admin_directives";
    private const string Status = "nginx_status_directives";

    [Fact]
    public void Load_LoadsPrefixBasedDirectivesFromAFile()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.NginxDirectivesPath, new() { ["plugins"] = "off" });

        Assert.True(configuration.HasDirective(Http, "variables_hash_bucket_size", "128"));
        Assert.True(configuration.HasDirective(Stream, "variables_hash_bucket_size", "128"));
        Assert.True(configuration.HasDirective(Http, "lua_shared_dict", "custom_cache 5m"));
        Assert.True(configuration.HasDirective(Stream, "lua_shared_dict", "custom_cache 5m"));
        Assert.True(configuration.HasDirective(Proxy, "proxy_bind", "127.0.0.1"));
        Assert.True(configuration.HasDirective(StreamProxy, "proxy_bind", "127.0.0.1"));
        Assert.True(configuration.HasDirective(Admin, "server_tokens", "off"));
    }

    [Fact]
    public void Load_QuotesNumericPrefixBasedDirectives()
    {
        var result = TestConfiguration.Load(overrides: new() { ["nginx_http_max_pending_timers"] = 4096 });

        Assert.Null(result.Error);
        Assert.True(result.Configuration!.HasDirective(Http, "max_pending_timers", "4096"));
    }

    [Fact]
    public void Load_AppliesPrecedenceToPrefixBasedDirectives()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.NginxDirectivesPath, new()
        {
            ["nginx_http_variables_hash_bucket_size"] = "256",
            ["nginx_stream_variables_hash_bucket_size"] = "256",
            ["nginx_http_lua_shared_dict"] = "custom_cache 2m",
            ["nginx_stream_lua_shared_dict"] = "custom_cache 2m",
            ["nginx_proxy_proxy_bind"] = "127.0.0.2",
            ["nginx_sproxy_proxy_bind"] = "127.0.0.2",
            ["nginx_admin_server_tokens"] = "build",
            ["plugins"] = "off",
        });

        Assert.True(configuration.HasDirective(Http, "variables_hash_bucket_size", "256"));
        Assert.True(configuration.HasDirective(Stream, "variables_hash_bucket_size", "256"));
        Assert.True(configuration.HasDirective(Http, "lua_shared_dict", "custom_cache 2m"));
        Assert.True(configuration.HasDirective(Stream, "lua_shared_dict", "custom_cache 2m"));
        Assert.True(configuration.HasDirective(Proxy, "proxy_bind", "127.0.0.2"));
        Assert.True(configuration.HasDirective(StreamProxy, "proxy_bind", "127.0.0.2"));
        Assert.True(configuration.HasDirective(Admin, "server_tokens", "build"));
        Assert.True(configuration.HasDirective(Status, "client_body_buffer_size", "8k"));
    }
}
