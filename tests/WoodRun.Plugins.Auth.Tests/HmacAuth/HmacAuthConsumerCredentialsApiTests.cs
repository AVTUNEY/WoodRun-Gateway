using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.Tests.Support;
using WoodRun.Plugins.Testing;
using WoodRun.Schema;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthConsumerCredentialsApiTests(HmacApiFixture fixture) : IClassFixture<HmacApiFixture>
{
    [Fact(DisplayName = "POST [SUCCESS] should create a hmac-auth credential", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Creates_a_credential()
    {
    }

    [Fact(DisplayName = "POST [SUCCESS] should create a hmac-auth credential with a random secret")]
    public void Creates_a_credential_with_a_random_secret()
    {
        var processed = HmacCredentialSchema.Process(HmacCredentialSchema.WithConsumer("""{"username":"bob"}"""), ProcessContext.Insert);

        Assert.Null(processed.Errors);
        Assert.False(string.IsNullOrEmpty(processed.Data!["secret"]!.GetValue<string>()));
        Assert.Null(HmacCredentialSchema.Insert(HmacCredentialSchema.WithConsumer("""{"username":"bob"}""")));
    }

    [Fact(DisplayName = "POST [SUCCESS] should create a hmac-auth credential with tags")]
    public void Creates_a_credential_with_tags()
    {
        var entity = HmacCredentialSchema.WithConsumer("""{"username":"bobby","tags":["tag1","tag2"]}""");
        var processed = HmacCredentialSchema.Process(entity, ProcessContext.Insert);

        Assert.Null(HmacCredentialSchema.Insert(entity));
        Assert.Equal(HmacCredentialSchema.ConsumerId, processed.Data!["consumer"]!["id"]!.GetValue<string>());
        Assert.Equal("tag1", processed.Data["tags"]![0]!.GetValue<string>());
        Assert.Equal("tag2", processed.Data["tags"]![1]!.GetValue<string>());
    }

    [Fact(DisplayName = "POST [FAILURE] should return proper errors")]
    public void Returns_proper_errors() =>
        Assert.Equal("""{"username":"required field missing"}""", RawJson.Of(HmacCredentialSchema.Insert(HmacCredentialSchema.WithConsumer("{}"))!.ToJson()));

    [Fact(DisplayName = "GET should retrieve all")]
    public async Task Retrieves_all()
    {
        var body = await fixture.Gateway.Admin.GetFromJsonAsync<JsonObject>("/consumers/bob/hmac-auth", TestContext.Current.CancellationToken);

        Assert.Single(body!["data"]!.AsArray());
    }

    [Fact]
    public async Task Answers_not_found_for_an_unknown_consumer()
    {
        using var response = await fixture.Gateway.Admin.GetAsync("/consumers/nobody/hmac-auth", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
