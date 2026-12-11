using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeIssuer
{
    private const double LockTimeout = 30;
    private const string LockPlaceholder = "placeholder";

    public static async Task<(bool Ok, string? Error)> UpdateCertificateAsync(AcmeContext context, AcmeConfig config, string host, string? key, CancellationToken cancellationToken)
    {
        var logger = context.Runtime.Logger;
        var (storage, storageError) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            return (false, "can't create storage adapter: " + storageError);
        }

        var backoffKey = AcmeReservedWords.BackoffKeyPrefix + host;
        if (await BackoffAsync(context, storage, host, backoffKey, cancellationToken) is { } waiting)
        {
            return (false, waiting);
        }

        var lockKey = AcmeReservedWords.LockKeyPrefix + host;
        if (await storage.AddAsync(lockKey, LockPlaceholder, LockTimeout, cancellationToken) is { } lockError)
        {
            AcmeLog.UpdateAlreadyRunning(logger, host, lockError);
            return (false, null);
        }

        var (issued, error) = await IssueAsync(context, config, host, key, cancellationToken);
        if (issued is not null)
        {
            if (context.Runtime.IsDbless || context.Runtime.IsHybridMode)
            {
                var stored = new JsonObject { ["key"] = issued.Key, ["cert"] = issued.Cert };
                return (true, await storage.SetAsync(AcmeReservedWords.CertKeyKeyPrefix + host, CjsonText.Encode(stored), null, cancellationToken));
            }

            error = await AcmeCertKeys.SaveDaoAsync(context, host, issued.Key, issued.Cert, cancellationToken);
        }

        await BackOffAsync(context, config, storage, host, backoffKey, lockKey, cancellationToken);
        return (true, error);
    }

    private static async Task<string?> BackoffAsync(AcmeContext context, IAcmeStorage storage, string host, string backoffKey, CancellationToken cancellationToken)
    {
        var backoff = await storage.GetAsync(backoffKey, cancellationToken);
        if (backoff.Error is { } backoffError)
        {
            AcmeLog.BackoffReadFailed(context.Runtime.Logger, host, backoffError);
        }

        return long.TryParse(backoff.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var backoffUntil)
            ? string.Create(CultureInfo.InvariantCulture, $"please try again in {backoffUntil - context.Now} seconds for host {host} because of previous failure; this is configurable with config.fail_backoff_minutes")
            : null;
    }

    private static async Task<(AcmeCertKey? Issued, string? Error)> IssueAsync(AcmeContext context, AcmeConfig config, string host, string? key, CancellationToken cancellationToken)
    {
        if (await AcmeAccounts.CreateAsync(context, config, cancellationToken) is { } accountError)
        {
            return (null, accountError);
        }

        var (client, clientError) = await AcmeAccounts.NewClientAsync(context, config, cancellationToken);
        return client is null ? (null, clientError) : await OrderAsync(client, host, key, config, cancellationToken);
    }

    private static async Task<(AcmeCertKey? Issued, string? Error)> OrderAsync(AcmeClient client, string host, string? key, AcmeConfig config, CancellationToken cancellationToken)
    {
        if (await client.InitAsync(cancellationToken) is { } initError)
        {
            return (null, initError);
        }

        var (_, accountError) = await client.NewAccountAsync(cancellationToken);
        if (accountError is not null)
        {
            return (null, accountError);
        }

        key ??= config.CertType == AcmeSchema.RsaCertType ? AcmeKeys.CreateRsa((int)config.RsaKeySize) : AcmeKeys.CreateEllipticCurve();
        var (certificate, error) = await client.OrderCertificateAsync(key, [host], cancellationToken);
        return certificate is null
            ? (null, "could not create certificate for host: " + host + " err: " + error)
            : (new AcmeCertKey(certificate, key), null);
    }

    private static async Task BackOffAsync(AcmeContext context, AcmeConfig config, IAcmeStorage storage, string host, string backoffKey, string lockKey, CancellationToken cancellationToken)
    {
        var logger = context.Runtime.Logger;
        var waitSeconds = config.FailBackoffMinutes * 60;
        var until = ((long)(context.Now + waitSeconds)).ToString(CultureInfo.InvariantCulture);
        if (await storage.SetAsync(backoffKey, until, waitSeconds, cancellationToken) is { } setError)
        {
            AcmeLog.BackoffSetFailed(logger, host, setError);
        }

        if (await storage.DeleteAsync(lockKey, cancellationToken) is { } deleteError)
        {
            AcmeLog.LockDeleteFailed(logger, host, deleteError);
        }
    }
}
