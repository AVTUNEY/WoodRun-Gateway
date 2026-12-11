using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.Tests.Support;
using WoodRun.Schema.Errors;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthCredentialByKeyApiTests
{
    [Fact(DisplayName = "PUT does not create hmac-auth credential when missing consumer")]
    public void Put_requires_a_consumer() =>
        Assert.Equal("schema violation (consumer: required field missing)",
            SchemaViolationText.Format(HmacCredentialSchema.Upsert(JsonNode.Parse("""{"username":"bob"}""")!.AsObject())!));

    [Fact(DisplayName = "PUT creates hmac-auth credential", Skip = HmacSkipReasons.NeedsDatabase)]
    public void Put_creates_a_credential()
    {
    }
}
