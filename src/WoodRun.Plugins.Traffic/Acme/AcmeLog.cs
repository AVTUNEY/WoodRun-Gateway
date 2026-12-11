using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Traffic.Acme;

internal static partial class AcmeLog
{
    [LoggerMessage(EventId = 7101, Level = LogLevel.Error, Message = "found a key '{Key}', expected to be prefixed with namespace '{Namespace}'")]
    public static partial void UnexpectedNamespace(ILogger logger, string key, string @namespace);

    [LoggerMessage(EventId = 7102, Level = LogLevel.Debug, Message = "configured preferred chain issuer CN \"{Preferred}\" not found in default chain, downloading alternate chain: {Error}")]
    public static partial void ChainNotPreferred(ILogger logger, string preferred, string error);

    [LoggerMessage(EventId = 7103, Level = LogLevel.Information, Message = "WoodRun is running in Hybrid mode, wait for {Seconds} seconds for ACME challenges to propogate")]
    public static partial void WaitingForPropagation(ILogger logger, double seconds);

    [LoggerMessage(EventId = 7104, Level = LogLevel.Warning, Message = "failed to read backoff status for {Host} : {Error}")]
    public static partial void BackoffReadFailed(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7105, Level = LogLevel.Information, Message = "update_certificate for {Host} is already running: {Error}")]
    public static partial void UpdateAlreadyRunning(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7106, Level = LogLevel.Warning, Message = "failed to set fallback key for {Host}: {Error}")]
    public static partial void BackoffSetFailed(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7107, Level = LogLevel.Warning, Message = "failed to delete update_certificate lock for {Host}: {Error}")]
    public static partial void LockDeleteFailed(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7108, Level = LogLevel.Warning, Message = "error finding sni entity: {Error}")]
    public static partial void SniLookupFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7109, Level = LogLevel.Warning, Message = "error cleaning up certificate entity {Id}: {Error}")]
    public static partial void CertificateCleanupFailed(ILogger logger, string id, string error);

    [LoggerMessage(EventId = 7110, Level = LogLevel.Information, Message = "SNI {Host} is not found in WoodRun database")]
    public static partial void SniNotFound(ILogger logger, string host);

    [LoggerMessage(EventId = 7111, Level = LogLevel.Warning, Message = "certificate for SNI {Host} is not found in WoodRun database")]
    public static partial void CertificateNotFound(ILogger logger, string host);

    [LoggerMessage(EventId = 7112, Level = LogLevel.Error, Message = "can't create storage adapter: {Error}")]
    public static partial void StorageFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7113, Level = LogLevel.Error, Message = "can't list renew hosts: {Error}")]
    public static partial void RenewListFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7114, Level = LogLevel.Warning, Message = "can't set renew_last_run: {Error}")]
    public static partial void RenewLastRunFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7115, Level = LogLevel.Information, Message = "can't parse cert stored in storage: {Error}")]
    public static partial void CertificateUnparsable(ILogger logger, string error);

    [LoggerMessage(EventId = 7116, Level = LogLevel.Error, Message = "can't read renew conf {Key}: {Error}")]
    public static partial void RenewConfigUnreadable(ILogger logger, string key, string error);

    [LoggerMessage(EventId = 7117, Level = LogLevel.Information, Message = "certificate for host {Host} is not due for renewal")]
    public static partial void NotDue(ILogger logger, string host);

    [LoggerMessage(EventId = 7118, Level = LogLevel.Error, Message = "error loading existing certkey for host: {Host}: {Error}")]
    public static partial void CertKeyLoadFailed(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7119, Level = LogLevel.Warning, Message = "deleting renewal config for host: {Host}")]
    public static partial void DeletingRenewConfig(ILogger logger, string host);

    [LoggerMessage(EventId = 7120, Level = LogLevel.Information, Message = "renew certificate for host {Host}")]
    public static partial void Renewing(ILogger logger, string host);

    [LoggerMessage(EventId = 7121, Level = LogLevel.Error, Message = "failed to renew certificate: {Error}")]
    public static partial void RenewFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7122, Level = LogLevel.Warning, Message = "can't load cert and key from storage: {Error}")]
    public static partial void CertKeyUnavailable(ILogger logger, string error);

    [LoggerMessage(EventId = 7123, Level = LogLevel.Error, Message = "creating new certificate through proxy side with \"woodrun\" storage in Hybrid mode is not supported; consider create certificate using Admin API or use other external storages")]
    public static partial void HybridWoodRunStorage(ILogger logger);

    [LoggerMessage(EventId = 7124, Level = LogLevel.Error, Message = "failed to update certificate for host: {Host} err:{Error}")]
    public static partial void UpdateFailed(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7125, Level = LogLevel.Error, Message = "failed to store renew config for host: {Host} err:{Error}")]
    public static partial void StoreRenewFailed(ILogger logger, string host, string error);

    [LoggerMessage(EventId = 7126, Level = LogLevel.Error, Message = "failed to create account:{Error}")]
    public static partial void AccountFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7127, Level = LogLevel.Error, Message = "failed to create acme client:{Error}")]
    public static partial void ClientFailed(ILogger logger, string error);

    [LoggerMessage(EventId = 7128, Level = LogLevel.Information, Message = "renew storage configured in acme plugin")]
    public static partial void RenewStarted(ILogger logger);

    [LoggerMessage(EventId = 7129, Level = LogLevel.Warning, Message = "[acme]{Host} is defined in renew_config but its cert and key is missing")]
    public static partial void RenewHostMissing(ILogger logger, string host);

    [LoggerMessage(EventId = 7130, Level = LogLevel.Error, Message = "acme background task failed: {Error}")]
    public static partial void BackgroundFailed(ILogger logger, string error);
}
