using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.Tests.Support;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthConsumerCredentialApiTests(HmacApiFixture fixture) : IClassFixture<HmacApiFixture>
{
    [Fact(DisplayName = "GET should retrieve by id")]
    public async Task Retrieves_by_id()
    {
        var body = await GetAsync("/consumers/bob/hmac-auth/" + HmacApiFixture.BobCredentialId);

        Assert.Equal(HmacApiFixture.BobCredentialId, body!["id"]!.GetValue<string>());
    }

    [Fact(DisplayName = "GET should retrieve by username")]
    public async Task Retrieves_by_username()
    {
        var body = await GetAsync("/consumers/bob/hmac-auth/bob");

        Assert.Equal(HmacApiFixture.BobCredentialId, body!["id"]!.GetValue<string>());
    }

    [Fact(DisplayName = "PATCH [SUCCESS] should update a credential by id", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Updates_by_id()
    {
    }

    [Fact(DisplayName = "PATCH [SUCCESS] should update a credential by username", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Updates_by_username()
    {
    }

    [Fact(DisplayName = "PATCH [FAILURE] should return proper errors")]
    public void Patch_returns_proper_errors() =>
        Assert.Equal("""{"username":"length must be at least 1"}""", RawJson.Of(HmacCredentialSchema.Update(JsonNode.Parse("""{"username":""}""")!.AsObject())!.ToJson()));

    [Fact(DisplayName = "PUT [SUCCESS] should create and update", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Creates_and_updates()
    {
    }

    [Fact(DisplayName = "PUT [FAILURE] should return proper errors")]
    public void Put_returns_proper_errors() =>
        Assert.Equal("""{"secret":"expected a string"}""", RawJson.Of(HmacCredentialSchema.Upsert(HmacCredentialSchema.WithConsumer("""{"username":"foo","secret":123}"""))!.ToJson()));

    [Fact(DisplayName = "DELETE [FAILURE] should return proper errors", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Delete_returns_proper_errors()
    {
    }

    [Fact(DisplayName = "DELETE [SUCCESS] should delete a credential", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Deletes_a_credential()
    {
    }

    private Task<JsonObject?> GetAsync(string path) =>
        fixture.Gateway.Admin.GetFromJsonAsync<JsonObject>(path, TestContext.Current.CancellationToken);
}
