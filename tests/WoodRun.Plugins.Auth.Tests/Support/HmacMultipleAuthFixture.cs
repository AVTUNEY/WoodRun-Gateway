namespace WoodRun.Plugins.Auth.Tests.Support;

public sealed class HmacMultipleAuthFixture : IAsyncLifetime
{
    public const string AnonymousId = "d0000000-0000-4000-8000-000000000001";
    public const string MickeyId = "d0000000-0000-4000-8000-000000000002";
    public const string AladdinId = "d0000000-0000-4000-8000-000000000003";

    private HmacEchoUpstream? _upstream;
    private HmacGateway? _gateway;

    public static string Authorization { get; } =
        $"hmac username=\"Aladdin\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{HmacSigner.Sha1("OpenSesame", "date: " + HmacSigner.Date)}\"";

    internal HmacGateway Gateway => _gateway ?? throw new InvalidOperationException("the gateway is not started");

    public async ValueTask InitializeAsync()
    {
        _upstream = await HmacEchoUpstream.StartHttpAsync();
        _gateway = await HmacGateway.StartAsync(Config(_upstream.Port));
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }
    }

    private static string Config(int port) => $$$"""
        {"_format_version":"3.0",
         "consumers":[
           {"id":"{{{AnonymousId}}}","username":"Anonymous"},
           {"id":"{{{MickeyId}}}","username":"Mickey","keyauth_credentials":[{"key":"Mouse"}]},
           {"id":"{{{AladdinId}}}","username":"Aladdin","hmacauth_credentials":[{"username":"Aladdin","secret":"OpenSesame"}]}],
         "services":[
           {"name":"service1","url":"http://127.0.0.1:{{{port}}}/request","routes":[
             {"name":"logical-and","hosts":["logical-and.test"],"protocols":["http","https"],
              "plugins":[{"name":"hmac-auth"},{"name":"key-auth"}]}]},
           {"name":"service2","url":"http://127.0.0.1:{{{port}}}/request","routes":[
             {"name":"logical-or","hosts":["logical-or.test"],"protocols":["http","https"],
              "plugins":[{"name":"hmac-auth","config":{"anonymous":"{{{AnonymousId}}}"}},{"name":"key-auth","config":{"anonymous":"{{{AnonymousId}}}"}}]}]}]}
        """;
}
