using System.Net;
using System.Net.Http.Json;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthInvalidationTests
{
    private const string Host = "hmacauth.test";
    private const string ConsumerId = "a0000000-0000-4000-8000-000000000001";

    [Fact(DisplayName = "should invalidate when Hmac Auth Credential entity is deleted")]
    public async Task Invalidates_a_deleted_credential()
    {
        await using var upstream = await HmacEchoUpstream.StartHttpAsync();
        await using var gateway = await HmacGateway.StartAsync(Config(upstream.Port, Consumer(Credential("bob"))));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(gateway, "bob"));

        await ReloadAsync(gateway, Config(upstream.Port, Consumer("")));

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(gateway, "bob"));
    }

    [Fact(DisplayName = "should invalidate when Hmac Auth Credential entity is updated")]
    public async Task Invalidates_an_updated_credential()
    {
        await using var upstream = await HmacEchoUpstream.StartHttpAsync();
        await using var gateway = await HmacGateway.StartAsync(Config(upstream.Port, Consumer(Credential("bob"))));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(gateway, "bob"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(gateway, "hello123"));

        await ReloadAsync(gateway, Config(upstream.Port, Consumer(Credential("hello123"))));

        Assert.Equal(HttpStatusCode.OK, await SendAsync(gateway, "hello123"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(gateway, "bob"));
    }

    [Fact(DisplayName = "should invalidate when Consumer entity is deleted")]
    public async Task Invalidates_credentials_of_a_deleted_consumer()
    {
        await using var upstream = await HmacEchoUpstream.StartHttpAsync();
        await using var gateway = await HmacGateway.StartAsync(Config(upstream.Port, Consumer(Credential("hello123"))));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(gateway, "hello123"));

        await ReloadAsync(gateway, Config(upstream.Port, ""));

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(gateway, "hello123"));
    }

    private static async Task<HttpStatusCode> SendAsync(HmacGateway gateway, string username)
    {
        var signature = HmacSigner.Sha1("secret", "date: " + HmacSigner.Date);
        var authorization = $"\"hmac username=\"{username}\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{signature}\"";
        return (await HmacRequests.GetAsync(gateway.Proxy, Host, "/requests", ("date", HmacSigner.Date), ("authorization", authorization))).Status;
    }

    private static async Task ReloadAsync(HmacGateway gateway, string config)
    {
        using var response = await gateway.Admin.PostAsJsonAsync("/config", new { config }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static string Credential(string username) => $$"""{"username":"{{username}}","secret":"secret"}""";

    private static string Consumer(string credential) =>
        $$"""{"id":"{{ConsumerId}}","username":"consumer1","custom_id":"1234","hmacauth_credentials":[{{credential}}]}""";

    private static string Config(int port, string consumer) => $$$"""
        {"_format_version":"3.0",
         "consumers":[{{{consumer}}}],
         "services":[{"name":"mock","url":"http://127.0.0.1:{{{port}}}","routes":[
           {"name":"route","hosts":["{{{Host}}}"],"plugins":[{"name":"hmac-auth","config":{"clock_skew":3000}}]}]}]}
        """;
}
