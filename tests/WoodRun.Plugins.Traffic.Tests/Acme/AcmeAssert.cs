using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeAssert
{
    public static async Task<JsonObject> JsonAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(status == response.StatusCode, $"expected {(int)status} but got {(int)response.StatusCode}: {body}");
        return JsonNode.Parse(body)!.AsObject();
    }

    public static async Task<string> BodyAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(status == response.StatusCode, $"expected {(int)status} but got {(int)response.StatusCode}: {body}");
        return body;
    }

    public static string? CommonName(X500DistinguishedName name) =>
        name.EnumerateRelativeDistinguishedNames().FirstOrDefault(static part => part.GetSingleElementType().Value == "2.5.4.3")?.GetSingleElementValue();

    public static async Task<X509Certificate2> IssuedCertificateAsync(AcmeGateway gateway, string serverName, string? backgroundIssuer = null)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        var lastFailure = default(IOException);
        try
        {
            while (true)
            {
                deadline.Token.ThrowIfCancellationRequested();
                try
                {
                    var certificate = await gateway.ServerCertificateAsync(serverName, deadline.Token);
                    if (backgroundIssuer is null || CommonName(certificate.IssuerName) == backgroundIssuer)
                    {
                        return certificate;
                    }

                    certificate.Dispose();
                    await Task.Delay(TimeSpan.FromSeconds(AcmeCache.DefaultNegativeTtl), deadline.Token);
                }
                catch (IOException exception)
                {
                    lastFailure = exception;
                }
            }
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Issued certificate was not served for " + serverName, lastFailure);
        }
    }
}
