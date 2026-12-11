namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeReservedWords
{
    public const string RenewKeyPrefix = "woodrun_acme:renew_config:";
    public const string RenewLastRunKey = "woodrun_acme:renew_last_run";
    public const string CertKeyKeyPrefix = "woodrun_acme:cert_key:";
    public const string AccountKeyPrefix = "woodrun_acme:account:";
    public const string BackoffKeyPrefix = "woodrun_acme:fail_backoff:";
    public const string LockKeyPrefix = "woodrun_acme:update_lock:";

    public static IReadOnlyList<string> All { get; } = [RenewKeyPrefix, RenewLastRunKey, CertKeyKeyPrefix];
}
