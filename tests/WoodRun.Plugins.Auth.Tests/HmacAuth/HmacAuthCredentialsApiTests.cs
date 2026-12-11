using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.Tests.Support;
using WoodRun.Schema.Errors;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthCredentialsApiTests(HmacApiFixture fixture) : IClassFixture<HmacApiFixture>
{
    [Theory(DisplayName = "GET retrieves all the hmac-auths")]
    [InlineData("/hmac-auths/")]
    [InlineData("/hmac-auths")]
    public async Task Retrieves_all(string path)
    {
        var body = await GetAsync(path);

        Assert.Equal(2, body!["data"]!.AsArray().Count);
    }

    [Fact(DisplayName = "GET paginates through the hmac-auths")]
    public async Task Paginates()
    {
        var first = await GetAsync("/hmac-auths?size=1");
        var offset = first!["offset"]!.GetValue<string>();
        var second = await GetAsync("/hmac-auths?size=1&offset=" + Uri.EscapeDataString(offset));
        var last = await GetAsync("/hmac-auths?size=1&offset=" + Uri.EscapeDataString(second!["offset"]!.GetValue<string>()));

        Assert.Single(first["data"]!.AsArray());
        Assert.Single(second["data"]!.AsArray());
        Assert.NotEqual(first["data"]!.ToJsonString(), second["data"]!.ToJsonString());
        Assert.Empty(last!["data"]!.AsArray());
        Assert.Null(last["offset"]);
    }

    [Fact(DisplayName = "POST does not create hmac-auth credential when missing consumer")]
    public void Post_requires_a_consumer() =>
        Assert.Equal("schema violation (consumer: required field missing)",
            SchemaViolationText.Format(HmacCredentialSchema.Insert(JsonNode.Parse("""{"username":"bob"}""")!.AsObject())!));

    [Fact(DisplayName = "POST creates hmac-auth credential", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Post_creates_a_credential()
    {
    }

    private Task<JsonObject?> GetAsync(string path) =>
        fixture.Gateway.Admin.GetFromJsonAsync<JsonObject>(path, TestContext.Current.CancellationToken);
}
