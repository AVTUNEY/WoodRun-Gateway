using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeIssuanceTests(AcmeIssuanceFixture fixture) : IClassFixture<AcmeIssuanceFixture>
{
    private AcmeGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "POST /acme orders a certificate over http-01 and the proxy serves it by SNI")]
    public async Task Admin_post_issues_a_certificate_served_by_sni()
    {
        using var response = await Gateway.AdminPostAsync("/acme", new { host = "acme.test" });

        var body = await AcmeAssert.JsonAsync(response, HttpStatusCode.Created);
        Assert.Equal("certificate for host acme.test is created", body["message"]!.GetValue<string>());
        Assert.Contains(fixture.Server.Ledger.Validations, line => line.StartsWith("acme.test valid ", StringComparison.Ordinal));
        using var served = await AcmeAssert.IssuedCertificateAsync(Gateway, "acme.test");
        Assert.Equal(AcmeFakeAuthority.AlternateRootName, AcmeAssert.CommonName(served.IssuerName));
        Assert.Equal("acme.test", AcmeAssert.CommonName(served.SubjectName));
    }

    [Fact(DisplayName = "GET /acme/certificates lists issued certificates and GET /acme/certificates/:host describes one")]
    public async Task Admin_lists_and_describes_certificates()
    {
        using var created = await Gateway.AdminPostAsync("/acme", new { host = "list.wild.test" });
        await AcmeAssert.JsonAsync(created, HttpStatusCode.Created);

        using var listed = await Gateway.Admin.GetAsync("/acme/certificates", TestContext.Current.CancellationToken);
        var data = (await AcmeAssert.JsonAsync(listed, HttpStatusCode.OK))["data"]!.AsArray();
        var entry = data.Single(item => item!["host"]!.GetValue<string>() == "list.wild.test")!;
        Assert.Equal(AcmeFakeAuthority.AlternateRootName, entry["issuer_cn"]!.GetValue<string>());
        Assert.True(entry["valid"]!.GetValue<bool>());
        Assert.Equal("id-ecPublicKey", entry["pubkey_type"]!.GetValue<string>());
        Assert.Matches("^([0-9A-F]{2}:){19}[0-9A-F]{2}$", entry["digest"]!.GetValue<string>());

        using var invalidOnly = await Gateway.Admin.GetAsync("/acme/certificates?invalid_only=false", TestContext.Current.CancellationToken);
        Assert.Empty((await AcmeAssert.JsonAsync(invalidOnly, HttpStatusCode.OK))["data"]!.AsArray());

        using var one = await Gateway.Admin.GetAsync("/acme/certificates/list.wild.test", TestContext.Current.CancellationToken);
        Assert.Equal("list.wild.test", (await AcmeAssert.JsonAsync(one, HttpStatusCode.OK))["data"]!["host"]!.GetValue<string>());

        using var missing = await Gateway.Admin.GetAsync("/acme/certificates/nope.test", TestContext.Current.CancellationToken);
        Assert.Equal("Certificate for host nope.testnot found in storage", (await AcmeAssert.JsonAsync(missing, HttpStatusCode.NotFound))["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "a TLS handshake for a matching domain without certificate serves the default one and issues in the background")]
    public async Task Handshake_without_certificate_issues_in_background()
    {
        using var first = await Gateway.ServerCertificateAsync("tls.wild.test", TestContext.Current.CancellationToken);
        Assert.NotEqual(AcmeFakeAuthority.AlternateRootName, AcmeAssert.CommonName(first.IssuerName));

        using var served = await AcmeAssert.IssuedCertificateAsync(Gateway, "tls.wild.test", AcmeFakeAuthority.AlternateRootName);

        Assert.Equal("tls.wild.test", AcmeAssert.CommonName(served.SubjectName));
        Assert.NotNull(Gateway.Shm.Get("woodrun_acme:renew_config:tls.wild.test"));
    }

    [Fact(DisplayName = "a handshake for a domain outside config.domains never triggers an order")]
    public async Task Handshake_outside_domains_is_ignored()
    {
        using var served = await Gateway.ServerCertificateAsync("outside.test", TestContext.Current.CancellationToken);
        await Task.Delay(500, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(fixture.Server.Ledger.Validations, line => line.StartsWith("outside.test ", StringComparison.Ordinal));
        Assert.Null(Gateway.Shm.Get("woodrun_acme:update_lock:outside.test"));
    }

    [Fact(DisplayName = "a failed order reports the challenge error and backs off the host")]
    public async Task Failed_order_backs_off()
    {
        using var failed = await Gateway.AdminPostAsync("/acme", new { host = "other.test" });
        var message = (await AcmeAssert.JsonAsync(failed, HttpStatusCode.InternalServerError))["message"]!.GetValue<string>();
        Assert.StartsWith("failed to update certificate: could not create certificate for host: other.test err: error checking challenge: challenge invalid: http-01: invalid: unexpected response 502", message, StringComparison.Ordinal);

        using var again = await Gateway.AdminPostAsync("/acme", new { host = "other.test" });
        var backoff = (await AcmeAssert.JsonAsync(again, HttpStatusCode.InternalServerError))["message"]!.GetValue<string>();
        Assert.Matches("^failed to update certificate: please try again in 30[0-9] seconds for host other.test because of previous failure; this is configurable with config.fail_backoff_minutes$", backoff);
    }

    [Theory(DisplayName = "POST /acme validates the host parameter")]
    [InlineData("""{}""", "host must be provided and containing a single domain")]
    [InlineData("""{"host":["a.test","b.test"]}""", "host must be provided and containing a single domain")]
    [InlineData("""{"host":"acme.test:8443"}""", "port is not allowed in host")]
    [InlineData("""{"host":"other.test","test_http_challenge_flow":true}""", "problem found running sanity check for other.test: host is not included in plugin config.domains")]
    [InlineData("""{"host":"other.test","test_http_challenge_flow":"true"}""", "problem found running sanity check for other.test: host is not included in plugin config.domains")]
    public async Task Admin_post_validates_host(string body, string expected)
    {
        using var response = await Gateway.AdminPostAsync("/acme", JsonNode.Parse(body)!);

        Assert.Equal(expected, (await AcmeAssert.JsonAsync(response, HttpStatusCode.BadRequest))["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "PATCH /acme starts the renewal process")]
    public async Task Admin_patch_starts_renewal()
    {
        using var response = await Gateway.Admin.PatchAsync("/acme", null, TestContext.Current.CancellationToken);

        Assert.Equal("Renewal process started successfully", (await AcmeAssert.JsonAsync(response, HttpStatusCode.Accepted))["message"]!.GetValue<string>());
    }
}
