using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeRenewal
{
    public const long DaySeconds = 86400;

    private const long RenewWindowDays = 90;
    private const string LocalTimeFormat = "yyyy-MM-dd HH:mm:ss";

    public static async Task<string?> StoreRenewConfigAsync(AcmeContext context, AcmeConfig config, string host, CancellationToken cancellationToken)
    {
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            return error;
        }

        var renew = new JsonObject { ["host"] = host, ["expire_at"] = context.Now + (DaySeconds * RenewWindowDays) };
        return await storage.SetAsync(AcmeReservedWords.RenewKeyPrefix + host, CjsonText.Encode(renew), null, cancellationToken);
    }

    public static async Task<(IReadOnlyList<string>? Hosts, string? Error)> LoadRenewHostsAsync(AcmeContext context, AcmeConfig config, CancellationToken cancellationToken)
    {
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            return (null, error);
        }

        var listed = await storage.ListAsync(AcmeReservedWords.RenewKeyPrefix, cancellationToken);
        return listed.Error is not null
            ? (null, listed.Error)
            : ([.. listed.Keys.Select(static key => key[AcmeReservedWords.RenewKeyPrefix.Length..])], null);
    }

    public static async Task RenewStorageAsync(AcmeContext context, AcmeConfig config, CancellationToken cancellationToken)
    {
        var logger = context.Runtime.Logger;
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            AcmeLog.StorageFailed(logger, error ?? "");
            return;
        }

        var listed = await storage.ListAsync(AcmeReservedWords.RenewKeyPrefix, cancellationToken);
        if (listed.Error is { } listError)
        {
            AcmeLog.RenewListFailed(logger, listError);
            return;
        }

        var localTime = TimeZoneInfo.ConvertTime(context.Runtime.Time.GetUtcNow(), context.Runtime.Time.LocalTimeZone);
        if (await storage.SetAsync(AcmeReservedWords.RenewLastRunKey, localTime.ToString(LocalTimeFormat, CultureInfo.InvariantCulture), null, cancellationToken) is { } setError)
        {
            AcmeLog.RenewLastRunFailed(logger, setError);
        }

        foreach (var key in listed.Keys)
        {
            await RenewOneAsync(context, config, storage, key, cancellationToken);
        }
    }

    public static bool CheckExpire(string cert, double thresholdSeconds, long now, ILogger logger)
    {
        try
        {
            using var certificate = X509Certificate2.CreateFromPem(cert);
            return new DateTimeOffset(certificate.NotAfter.ToUniversalTime()).ToUnixTimeSeconds() - thresholdSeconds <= now;
        }
        catch (CryptographicException exception)
        {
            AcmeLog.CertificateUnparsable(logger, exception.Message);
            return true;
        }
    }

    private static async Task RenewOneAsync(AcmeContext context, AcmeConfig config, IAcmeStorage storage, string key, CancellationToken cancellationToken)
    {
        var logger = context.Runtime.Logger;
        var read = await storage.GetAsync(key, cancellationToken);
        if (read.Error is not null || read.Value is null)
        {
            AcmeLog.RenewConfigUnreadable(logger, key, read.Error ?? "empty");
            return;
        }

        var renew = AcmeJson.TryParse(read.Value);
        var host = AcmeJson.Text(renew, "host") ?? "";
        var threshold = DaySeconds * config.RenewThresholdDays;
        if ((AcmeJson.Field(renew, "expire_at") as JsonValue)?.GetValue<double>() - threshold > context.Now)
        {
            AcmeLog.NotDue(logger, host);
            return;
        }

        var (certKey, error) = await AcmeCertKeys.LoadAsync(context, config, host, cancellationToken);
        if (error is not null)
        {
            AcmeLog.CertKeyLoadFailed(logger, host, error);
            return;
        }

        if (certKey is null)
        {
            AcmeLog.DeletingRenewConfig(logger, host);
            await storage.DeleteAsync(key, cancellationToken);
            return;
        }

        await RenewCertificateAsync(context, config, host, certKey, threshold, cancellationToken);
    }

    private static async Task RenewCertificateAsync(AcmeContext context, AcmeConfig config, string host, AcmeCertKey certKey, double threshold, CancellationToken cancellationToken)
    {
        if (!CheckExpire(certKey.Cert, threshold, context.Now, context.Runtime.Logger))
        {
            AcmeLog.NotDue(context.Runtime.Logger, host);
            return;
        }

        AcmeLog.Renewing(context.Runtime.Logger, host);
        var (_, error) = await AcmeIssuer.UpdateCertificateAsync(context, config, host, certKey.Key, cancellationToken);
        if (error is not null)
        {
            AcmeLog.RenewFailed(context.Runtime.Logger, error);
        }
    }
}
