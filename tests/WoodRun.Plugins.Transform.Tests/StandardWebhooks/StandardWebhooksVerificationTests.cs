using System.Net;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.StandardWebhooks;

public sealed class StandardWebhooksVerificationTests(WebhooksAccessFixture fixture) : IClassFixture<WebhooksAccessFixture>
{
    private const string MessageId = WebhooksSigner.MessageId;
    private const string Body = WebhooksRequests.JsonBody;
    private const string Lenient = WebhooksAccessConfig.LenientHost;

    private static readonly string _now = WebhooksSigner.Timestamp(WebhooksSigner.NowSeconds);

    [Fact]
    public async Task Rejects_tampered_body() =>
        (await SignedAsync(WebhooksAccessConfig.DefaultHost, _now, WebhooksSigner.Sign(_now, Body), """{"foo":"baz"}""")).AssertBadRequest();

    [Fact]
    public async Task Rejects_signature_from_another_secret() =>
        (await SignedAsync(WebhooksAccessConfig.DefaultHost, _now, WebhooksSigner.Sign("other", MessageId, _now, Body), Body)).AssertBadRequest();

    [Fact]
    public async Task Rejects_signature_without_version_prefix() =>
        (await SignedAsync(WebhooksAccessConfig.DefaultHost, _now, WebhooksSigner.Sign(_now, Body)["v1,".Length..], Body)).AssertBadRequest();

    [Fact]
    public async Task Rejects_several_space_separated_signatures_even_when_one_matches() =>
        (await SignedAsync(WebhooksAccessConfig.DefaultHost, _now, "v1,AAAA " + WebhooksSigner.Sign(_now, Body), Body)).AssertBadRequest();

    [Fact]
    public async Task Accepts_timestamps_in_the_future()
    {
        var future = WebhooksSigner.Timestamp(WebhooksSigner.NowSeconds + 3600);

        var response = await SignedAsync(WebhooksAccessConfig.DefaultHost, future, WebhooksSigner.Sign(future, Body), Body);

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Fact]
    public async Task Rejects_timestamp_older_than_tolerance_by_milliseconds()
    {
        var oldest = WebhooksSigner.Timestamp(WebhooksSigner.NowSeconds - 300);

        var response = await SignedAsync(WebhooksAccessConfig.DefaultHost, oldest, WebhooksSigner.Sign(oldest, Body), Body);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
    }

    [Fact]
    public async Task Signs_unparsable_timestamp_as_zero_when_tolerance_allows() =>
        Assert.Equal(HttpStatusCode.OK, (await SignedAsync(Lenient, "XYZ", WebhooksSigner.Sign("0", Body), Body)).Status);

    [Fact]
    public async Task Signs_lua_normalised_timestamp_text() =>
        Assert.Equal(HttpStatusCode.OK, (await SignedAsync(Lenient, " 0x10 ", WebhooksSigner.Sign("16", Body), Body)).Status);

    [Fact]
    public async Task Infinite_timestamp_bypasses_tolerance() =>
        Assert.Equal(HttpStatusCode.OK, (await SignedAsync(WebhooksAccessConfig.DefaultHost, "inf", WebhooksSigner.Sign("inf", Body), Body)).Status);

    [Fact]
    public async Task Accepts_empty_webhook_id()
    {
        var signature = WebhooksSigner.Sign(WebhooksSigner.Secret, "", _now, Body);

        var response = await WebhooksRequests.PostAsync(fixture.Gateway.Proxy, Body, ("webhook-id", ""), ("webhook-signature", signature), ("webhook-timestamp", _now));

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    [Theory]
    [InlineData("webhook-id")]
    [InlineData("webhook-signature")]
    [InlineData("webhook-timestamp")]
    public async Task Rejects_each_missing_header(string missing)
    {
        (string Name, string Value)[] headers = [("webhook-id", MessageId), ("webhook-signature", WebhooksSigner.Sign(_now, Body)), ("webhook-timestamp", _now)];

        var response = await WebhooksRequests.PostAsync(fixture.Gateway.Proxy, Body, [.. headers.Where(header => header.Name != missing)]);

        response.AssertBadRequest();
    }

    private Task<WebhooksResponse> SignedAsync(string host, string timestamp, string signature, string body) =>
        WebhooksRequests.PostAsync(fixture.Gateway.Proxy, host, body, ("webhook-id", MessageId), ("webhook-signature", signature), ("webhook-timestamp", timestamp));
}
