using System.Net;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.StandardWebhooks;

public sealed class StandardWebhooksAccessTests(WebhooksAccessFixture fixture) : IClassFixture<WebhooksAccessFixture>
{
    private const string MessageId = WebhooksSigner.MessageId;
    private const string Body = WebhooksRequests.JsonBody;

    private static readonly string _now = WebhooksSigner.Timestamp(WebhooksSigner.NowSeconds);

    [Fact(DisplayName = "standard-webhooks: (Access) rejects missing headers")]
    public async Task Rejects_missing_headers()
    {
        var response = await PostAsync(Body, ("webhook-id", MessageId), ("webhook-timestamp", _now));

        response.AssertBadRequest();
    }

    [Fact(DisplayName = "standard-webhooks: (Access) rejects invalid timestamp")]
    public async Task Rejects_invalid_timestamp()
    {
        var response = await PostAsync(Body, ("webhook-id", MessageId), ("webhook-signature", "asdf"), ("webhook-timestamp", "XYZ"));

        response.AssertBadRequest();
    }

    [Fact(DisplayName = "standard-webhooks: (Access) rejects missing body")]
    public async Task Rejects_missing_body()
    {
        var response = await PostAsync(null, ("webhook-id", MessageId), ("webhook-signature", "asdf"), ("webhook-timestamp", _now));

        response.AssertBadRequest();
    }

    [Fact(DisplayName = "standard-webhooks: (Access) accepts correct signature")]
    public async Task Accepts_correct_signature()
    {
        var signature = WebhooksSigner.Sign(_now, Body);

        var response = await PostAsync(Body, ("webhook-id", MessageId), ("webhook-signature", signature), ("webhook-timestamp", _now));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(Body, response.Body);
    }

    [Fact(DisplayName = "standard-webhooks: (Access) fails because the timestamp tolerance is exceeded")]
    public async Task Rejects_timestamp_beyond_tolerance()
    {
        var timestamp = WebhooksSigner.Timestamp(WebhooksSigner.NowSeconds - 6 * 60);
        var signature = WebhooksSigner.Sign(timestamp, Body);

        var response = await PostAsync(Body, ("webhook-id", MessageId), ("webhook-signature", signature), ("webhook-timestamp", timestamp));

        response.AssertBadRequest();
    }

    private Task<WebhooksResponse> PostAsync(string? body, params (string Name, string Value)[] headers) =>
        WebhooksRequests.PostAsync(fixture.Gateway.Proxy, body, headers);
}
