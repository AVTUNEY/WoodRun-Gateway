using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeRedisAuthenticationTests : IAsyncLifetime
{
    private const string Password = "passdefault";
    private const string WrongPass = "authentication failed WRONGPASS invalid username-password pair or user is disabled.";

    private AcmeFakeRedis _redis = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync()
    {
        _redis = AcmeFakeRedis.Start(Password);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync() => await _redis.DisposeAsync();

    [Theory(DisplayName = "Plugin: acme (storage.redis) redis authentication happy path")]
    [InlineData("default", Password, null)]
    [InlineData(null, null, Password)]
    [InlineData(null, Password, null)]
    public async Task Connects_with_credentials(string? username, string? password, string? auth)
    {
        var storage = Storage(username, password, auth);

        Assert.Null(await storage.SetAsync("foo", "bar", 10, Token));
        Assert.Equal(AcmeStorageRead.Found("bar"), await storage.GetAsync("foo", Token));
    }

    [Theory(DisplayName = "Plugin: acme (storage.redis) redis authentication unhappy path")]
    [InlineData("default", null, "can't select database NOAUTH Authentication required.")]
    [InlineData("wrongusername", null, "can't select database NOAUTH Authentication required.")]
    [InlineData(null, "wrongpassword", WrongPass)]
    [InlineData("default", "wrongpassword", WrongPass)]
    [InlineData("gateway", Password, WrongPass)]
    public async Task Refuses_bad_credentials(string? username, string? password, string expected)
    {
        var storage = Storage(username, password, null);

        Assert.Equal(expected, await storage.SetAsync("foo", "bar", 10, Token));
    }

    private AcmeRedisStorage Storage(string? username, string? password, string? auth) =>
        new(new AcmeRedisOptions { Port = _redis.Port, Database = 0, Username = username, Password = password, Auth = auth }, NullLogger.Instance);
}
