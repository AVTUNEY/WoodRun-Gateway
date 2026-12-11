using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeFinalizer(AcmeTransport transport, TimeProvider time, string? preferredChain, ILogger logger)
{
    private const string PemChainContentType = "application/pem-certificate-chain";

    private static readonly int[] _waitBackoffSeries = [1, 1, 2, 3, 5, 8, 13, 21];

    public async Task<(JsonNode? Status, string? Error)> WatchOrderStatusAsync(string? orderUrl, string target, CancellationToken cancellationToken)
    {
        AcmePosted? status = null;
        foreach (var seconds in _waitBackoffSeries)
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds), time, cancellationToken);
            status = await transport.PostAsync(orderUrl, null, cancellationToken);
            if (status.Error is not null)
            {
                status = null;
                continue;
            }

            var current = status.Field("status");
            if (current == target)
            {
                break;
            }

            if (current == "invalid")
            {
                return (null, "challenge invalid: " + await ChallengeErrorsAsync(status.Json, cancellationToken));
            }
        }

        if (status is null)
        {
            return (null, "could not get order status");
        }

        return status.Field("status") == target ? (status.Json, null) : (null, "failed to wait for order status, got " + (status.Field("status") ?? "nil"));
    }

    public async Task<(string? Certificate, string? Error)> FinalizeAsync(string? finalizeUrl, string? orderUrl, byte[] csr, CancellationToken cancellationToken)
    {
        var finalized = await transport.PostAsync(finalizeUrl, new JsonObject { ["csr"] = AcmeBase64Url.Encode(csr) }, cancellationToken);
        if (finalized.Error is not null)
        {
            return (null, "failed to send finalize request: " + finalized.Error);
        }

        if (finalized.Field("certificate") is null && finalized.Field("status") == "valid")
        {
            return (null, "no certificate object returned " + (finalized.Field("detail") ?? ""));
        }

        var (order, error) = await WatchOrderStatusAsync(orderUrl, "valid", cancellationToken);
        if (AcmeJson.Text(order, "certificate") is not { } certificateUrl)
        {
            return (null, "error checking finalize: " + error);
        }

        var downloaded = await transport.PostAsync(certificateUrl, null, cancellationToken);
        if (downloaded.Error is not null)
        {
            return (null, "failed to fetch certificate: " + downloaded.Error);
        }

        var contentType = downloaded.Reply?.ContentType;
        if (contentType is not null && !contentType[..Math.Min(contentType.Length, PemChainContentType.Length)].Equals(PemChainContentType, StringComparison.OrdinalIgnoreCase))
        {
            return (null, "wrong content type, got " + contentType);
        }

        return (preferredChain is null ? downloaded.Text : await PreferredChainAsync(downloaded, preferredChain, cancellationToken), null);
    }

    private async Task<string> PreferredChainAsync(AcmePosted downloaded, string preferred, CancellationToken cancellationToken)
    {
        var (matches, error) = AcmeChain.CheckRootIssuer(downloaded.Text, preferred);
        if (matches)
        {
            return downloaded.Text;
        }

        AcmeLog.ChainNotPreferred(logger, preferred, error ?? "");
        if (AcmeChain.AlternateLink(downloaded.Reply?.HeaderValues("Link") ?? []) is not { } alternate)
        {
            return downloaded.Text;
        }

        var alternative = await transport.PostAsync(alternate, null, cancellationToken);
        return alternative.Error is null && AcmeChain.CheckRootIssuer(alternative.Text, preferred).Matches ? alternative.Text : downloaded.Text;
    }

    private async Task<string> ChallengeErrorsAsync(JsonNode? order, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        foreach (var authorization in AcmeJson.Field(order, "authorizations") as JsonArray ?? [])
        {
            var status = await transport.PostAsync(AcmeJson.String(authorization), null, cancellationToken);
            foreach (var challenge in AcmeJson.Field(status.Json, "challenges") as JsonArray ?? [])
            {
                var message = AcmeJson.Text(challenge, "type") + ": " + AcmeJson.Text(challenge, "status");
                if (AcmeJson.Text(AcmeJson.Field(challenge, "error"), "detail") is { } detail)
                {
                    message += ": " + detail;
                }

                errors.Add(message);
            }
        }

        return string.Join("; ", errors);
    }
}
