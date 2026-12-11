using System.Text.Json.Nodes;
using WoodRun.Admin.Entities;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Tests.Entities;

public sealed class CertificateKeysTests
{
    [Theory]
    [InlineData("""{"snis":["a.test"]}""", "b.test", true, """["a.test","b.test"]""")]
    [InlineData("""{"snis":["a.test","b.test"]}""", "b.test", true, """["a.test","b.test"]""")]
    [InlineData("""{"snis":"a.test"}""", "b.test", true, """["a.test","b.test"]""")]
    [InlineData("""{"snis":"a.test"}""", "a.test", true, """["a.test"]""")]
    [InlineData("""{"snis":"a.test"}""", "b.test", false, """["a.test"]""")]
    [InlineData("""{}""", "b.test", true, "null")]
    [InlineData("""{"snis":null}""", "b.test", true, "null")]
    [InlineData("""{}""", null, false, "absent")]
    public void Prepares_the_sni_list_like_the_certificate_routes(string body, string? sniName, bool isPut, string expected)
    {
        var request = new WriteRequest(JsonNode.Parse(body)!.AsObject(), null);

        CertificateKeys.PrepareSnis(request, sniName, isPut);

        var actual = request.Values.TryGetPropertyValue("snis", out var snis) ? snis?.ToJsonString() ?? "null" : "absent";
        Assert.Equal(expected, actual);
    }
}
