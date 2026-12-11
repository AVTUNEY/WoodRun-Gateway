using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeRenewalTests
{
    private const string Lock = "woodrun_acme:update_lock:acme.test";

    [Fact(DisplayName = "PATCH /acme renews a stored certificate that is due, keeping its private key")]
    public async Task Renews_due_certificate_with_the_same_key()
    {
        await using var stack = await AcmeStack.StartAsync(""","renew_threshold_days":100""");
        using var created = await stack.CreateAsync("acme.test");
        await AcmeAssert.JsonAsync(created, HttpStatusCode.Created);
        var original = Stored(stack);
        Assert.NotNull(stack.Gateway.Shm.Get(Lock));
        stack.Gateway.Shm.Delete(Lock);

        using var renewal = await stack.Gateway.Admin.PatchAsync("/acme", null, TestContext.Current.CancellationToken);
        await AcmeAssert.JsonAsync(renewal, HttpStatusCode.Accepted);

        var renewed = original;
        for (var attempt = 0; attempt < 200 && renewed["cert"]!.GetValue<string>() == original["cert"]!.GetValue<string>(); attempt++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
            renewed = Stored(stack);
        }

        Assert.NotEqual(original["cert"]!.GetValue<string>(), renewed["cert"]!.GetValue<string>());
        Assert.Equal(original["key"]!.GetValue<string>(), renewed["key"]!.GetValue<string>());
        Assert.NotNull(stack.Gateway.Shm.Get("woodrun_acme:renew_last_run"));
    }

    [Fact(DisplayName = "a DB-less order keeps the update lock until its timeout so other nodes do not order the same host")]
    public async Task Keeps_the_lock_after_dbless_issuance()
    {
        await using var stack = await AcmeStack.StartAsync();
        using var created = await stack.CreateAsync("acme.test");
        await AcmeAssert.JsonAsync(created, HttpStatusCode.Created);

        using var again = await stack.CreateAsync("acme.test");

        await AcmeAssert.JsonAsync(again, HttpStatusCode.Created);
        Assert.Equal("placeholder", stack.Gateway.Shm.Get(Lock));
        Assert.Single(stack.Server.Ledger.Orders);
    }

    [Fact(DisplayName = "PATCH /acme leaves a certificate alone while its renew config is not due")]
    public async Task Skips_certificate_not_due()
    {
        await using var stack = await AcmeStack.StartAsync();
        using var created = await stack.CreateAsync("acme.test");
        await AcmeAssert.JsonAsync(created, HttpStatusCode.Created);
        var original = Stored(stack);

        using var renewal = await stack.Gateway.Admin.PatchAsync("/acme", null, TestContext.Current.CancellationToken);
        await AcmeAssert.JsonAsync(renewal, HttpStatusCode.Accepted);
        for (var attempt = 0; attempt < 50 && stack.Gateway.Shm.Get("woodrun_acme:renew_last_run") is null; attempt++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.NotNull(stack.Gateway.Shm.Get("woodrun_acme:renew_last_run"));
        Assert.Equal(original.ToJsonString(), Stored(stack).ToJsonString());
    }

    private static JsonNode Stored(AcmeStack stack) => JsonNode.Parse(stack.Gateway.Shm.Get("woodrun_acme:cert_key:acme.test")!)!;
}
