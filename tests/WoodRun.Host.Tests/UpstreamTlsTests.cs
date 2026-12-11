using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace WoodRun.Host.Tests;

public sealed class UpstreamTlsTests
{
    [Fact]
    public async Task Services_present_their_client_certificate()
    {
        var server = TestCertificates.Create("upstream.test", authority: true);
        var client = TestCertificates.Create("woodrun-client", authority: false);
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, server.Certificate, requireClientCertificate: true, static app =>
            app.Run(static context => context.Response.WriteAsync(context.Connection.ClientCertificate?.Subject ?? "none")));
        await using var gateway = await TestGateway.StartAsync(Config(upstream.Port, client, caCertificate: null, verify: false));

        var body = await gateway.Proxy.GetStringAsync("/tls", TestContext.Current.CancellationToken);

        Assert.Equal("CN=woodrun-client", body);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.BadGateway)]
    public async Task Verification_trusts_only_the_listed_authorities(bool trustUpstream, HttpStatusCode expected)
    {
        var server = TestCertificates.Create("upstream.test", authority: true);
        var other = TestCertificates.Create("someone-else", authority: true);
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, server.Certificate, requireClientCertificate: false, static app =>
            app.Run(static context => context.Response.WriteAsync("ok")));
        await using var gateway = await TestGateway.StartAsync(Config(upstream.Port, client: null, trustUpstream ? server.CertificatePem : other.CertificatePem, verify: true));

        using var response = await gateway.Proxy.GetAsync("/tls", TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    private static string Config(int port, (System.Security.Cryptography.X509Certificates.X509Certificate2 Certificate, string CertificatePem, string KeyPem)? client, string? caCertificate, bool verify)
    {
        var service = new JsonObject
        {
            ["name"] = "svc",
            ["url"] = $"https://127.0.0.1:{port}",
            ["tls_verify"] = verify,
            ["routes"] = new JsonArray(new JsonObject { ["name"] = "r", ["paths"] = new JsonArray("/tls") }),
        };
        var config = new JsonObject { ["_format_version"] = "3.0", ["services"] = new JsonArray(service) };
        if (client is { } pair)
        {
            config["certificates"] = new JsonArray(new JsonObject { ["id"] = "6f1a2b3c-0000-4000-8000-000000000001", ["cert"] = pair.CertificatePem, ["key"] = pair.KeyPem });
            service["client_certificate"] = new JsonObject { ["id"] = "6f1a2b3c-0000-4000-8000-000000000001" };
        }

        if (caCertificate is not null)
        {
            config["ca_certificates"] = new JsonArray(new JsonObject { ["id"] = "6f1a2b3c-0000-4000-8000-000000000002", ["cert"] = caCertificate });
            service["ca_certificates"] = new JsonArray("6f1a2b3c-0000-4000-8000-000000000002");
        }

        return config.ToJsonString(new JsonSerializerOptions());
    }
}
