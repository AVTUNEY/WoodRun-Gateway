using System.Buffers.Text;
using System.Net;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeProtocolTests
{
    [Fact(DisplayName = "the default chain is kept when no preferred_chain is configured")]
    public async Task Keeps_default_chain()
    {
        await using var stack = await AcmeStack.StartAsync();

        using var response = await stack.CreateAsync("acme.test");

        await AcmeAssert.JsonAsync(response, HttpStatusCode.Created);
        using var served = await AcmeAssert.IssuedCertificateAsync(stack.Gateway, "acme.test");
        Assert.Equal(AcmeFakeAuthority.RootName, AcmeAssert.CommonName(served.IssuerName));
        Assert.Equal("acme.test", AcmeAssert.CommonName(served.SubjectName));
    }

    [Fact(DisplayName = "an account is registered with external account binding when the CA requires it")]
    public async Task Binds_external_account()
    {
        var settings = new AcmeFakeSettings { ExternalAccountRequired = true };
        var hmac = Base64Url.EncodeToString(settings.EabKey);
        await using var stack = await AcmeStack.StartAsync($$""","eab_kid":"{{settings.EabKid}}","eab_hmac_key":"{{hmac}}" """, settings);

        using var response = await stack.CreateAsync("acme.test");

        await AcmeAssert.JsonAsync(response, HttpStatusCode.Created);
        var payload = Assert.Single(stack.Server.Ledger.AccountPayloads);
        Assert.True(payload["termsOfServiceAgreed"]!.GetValue<bool>());
        Assert.Equal("mailto:someone@somedomain.test", payload["contact"]![0]!.GetValue<string>());
        Assert.NotNull(payload["externalAccountBinding"]);
    }

    [Fact(DisplayName = "a CA requiring external account binding is refused without eab credentials")]
    public async Task Refuses_missing_external_account()
    {
        await using var stack = await AcmeStack.StartAsync(settings: new AcmeFakeSettings { ExternalAccountRequired = true });

        using var response = await stack.CreateAsync("acme.test");

        var message = (await AcmeAssert.JsonAsync(response, HttpStatusCode.InternalServerError))["message"]!.GetValue<string>();
        Assert.Equal("failed to update certificate: CA requires external account binding, either define a eab_handler to automatically register account, or define eab_kid and eab_hmac_key for existing account", message);
    }

    [Fact(DisplayName = "a badNonce problem is retried once with the nonce from the error response")]
    public async Task Retries_bad_nonce_once()
    {
        await using var stack = await AcmeStack.StartAsync();
        stack.Server.Settings.RejectNextNonces = 1;

        using var response = await stack.CreateAsync("acme.test");

        await AcmeAssert.JsonAsync(response, HttpStatusCode.Created);
    }

    [Fact(DisplayName = "a second badNonce problem bails out")]
    public async Task Bails_out_on_second_bad_nonce()
    {
        await using var stack = await AcmeStack.StartAsync();
        stack.Server.Settings.RejectNextNonces = 2;

        using var response = await stack.CreateAsync("acme.test");

        var message = (await AcmeAssert.JsonAsync(response, HttpStatusCode.InternalServerError))["message"]!.GetValue<string>();
        Assert.Equal("failed to update certificate: failed to create account: bad nonce: failed again, bailing out", message);
    }

    [Fact(DisplayName = "an api_uri without a directory suffix is completed and a non-JSON directory is reported")]
    public async Task Reports_directory_failures()
    {
        await using var server = await AcmeFakeServer.StartAsync();
        await using var gateway = await AcmeGateway.StartAsync(AcmeDeclarations.Gateway(AcmeDeclarations.Issuing(server.Origin + "/missing/")));

        using var response = await gateway.AdminPostAsync("/acme", new { host = "acme.test" });

        var message = (await AcmeAssert.JsonAsync(response, HttpStatusCode.InternalServerError))["message"]!.GetValue<string>();
        Assert.Equal("failed to update certificate: acme directory listing failed: status code 404, content-type text/plain", message);
    }
}
