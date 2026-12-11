using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthCredentialConsumerApiTests(HmacApiFixture fixture) : IClassFixture<HmacApiFixture>
{
    [Theory(DisplayName = "GET retrieve consumer from a hmac-auth id or username")]
    [InlineData(HmacApiFixture.BobCredentialId)]
    [InlineData("bob")]
    public async Task Retrieves_the_consumer(string credential)
    {
        var consumer = await GetAsync("/consumers/" + HmacApiFixture.BobId);

        var body = await GetAsync("/hmac-auths/" + credential + "/consumer");

        Assert.Equal(consumer!.ToJsonString(), body!.ToJsonString());
        Assert.Equal("bob", body["username"]!.GetValue<string>());
        Assert.Equal("1234", body["custom_id"]!.GetValue<string>());
    }

    [Theory(DisplayName = "GET returns 404 for a random non-existing hmac-auth id or username")]
    [InlineData("8e2f1f7a-5b0c-4c55-9a52-3c1f0d3b2a11")]
    [InlineData("Xk3T9qLwZpR7vB2m")]
    public async Task Answers_not_found_for_an_unknown_credential(string credential)
    {
        using var response = await fixture.Gateway.Admin.GetAsync("/hmac-auths/" + credential + "/consumer", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private Task<JsonObject?> GetAsync(string path) =>
        fixture.Gateway.Admin.GetFromJsonAsync<JsonObject>(path, TestContext.Current.CancellationToken);
}
