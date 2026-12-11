using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeCertKeys
{
    public const string ManagedTag = "managed-by-acme";

    private const string Certificates = "certificates";
    private const string Snis = "snis";

    public static async Task<string?> SaveDaoAsync(AcmeContext context, string host, string? key, string cert, CancellationToken cancellationToken)
    {
        var database = context.Runtime.Services.Storage;
        if (database is null)
        {
            return "could not insert cert: [off] cannot create 'certificates' entities when not using a database";
        }

        var inserted = await database.InsertAsync(Certificates, new JsonObject { ["cert"] = cert, ["key"] = key, ["tags"] = Tags() }, null, cancellationToken);
        if (inserted.Error is not null || inserted.Entity?["id"]?.GetValue<string>() is not { } certificateId)
        {
            return "could not insert cert: " + inserted.Error;
        }

        var previous = await database.SelectByFieldAsync(Snis, "name", host, cancellationToken);
        if (previous.Error is { } selectError)
        {
            AcmeLog.SniLookupFailed(context.Runtime.Logger, selectError);
        }

        var sni = new JsonObject { ["certificate"] = new JsonObject { ["id"] = certificateId }, ["tags"] = Tags() };
        var upserted = await database.UpsertByFieldAsync(Snis, "name", host, sni, null, cancellationToken);
        if (upserted.Error is { } upsertError)
        {
            if ((await database.DeleteAsync(Certificates, certificateId, cancellationToken)).Error is { } cleanupError)
            {
                AcmeLog.CertificateCleanupFailed(context.Runtime.Logger, certificateId, cleanupError);
            }

            return "could not upsert sni: " + upsertError;
        }

        if (AcmeJson.Text(AcmeJson.Field(previous.Entity, "certificate"), "id") is { } oldId && (await database.DeleteAsync(Certificates, oldId, cancellationToken)).Error is { } deleteError)
        {
            AcmeLog.CertificateCleanupFailed(context.Runtime.Logger, oldId, deleteError);
        }

        return null;
    }

    public static async Task<(AcmeCertKey? CertKey, string? Error)> LoadAsync(AcmeContext context, AcmeConfig config, string host, CancellationToken cancellationToken)
    {
        if (context.Runtime.IsDbless || context.Runtime.IsHybridMode)
        {
            return await LoadFromStorageAsync(context, config, host, cancellationToken);
        }

        var database = context.Runtime.Services.Storage!;
        var sni = await database.SelectByFieldAsync(Snis, "name", host, cancellationToken);
        if (sni.Error is not null)
        {
            return (null, "can't read SNI entity");
        }

        if (sni.Entity is null)
        {
            AcmeLog.SniNotFound(context.Runtime.Logger, host);
            return (null, null);
        }

        if (AcmeJson.Text(AcmeJson.Field(sni.Entity, "certificate"), "id") is not { } certificateId)
        {
            return (null, "DAO returns empty SNI entity or Certificte entity");
        }

        var certificate = await database.SelectAsync(Certificates, certificateId, cancellationToken);
        if (certificate.Error is not null || certificate.Entity is null)
        {
            AcmeLog.CertificateNotFound(context.Runtime.Logger, host);
            return (null, null);
        }

        return (new AcmeCertKey(AcmeJson.Text(certificate.Entity, "cert") ?? "", AcmeJson.Text(certificate.Entity, "key")), null);
    }

    public static async Task<AcmeCached<X509Certificate2>> LoadCachedAsync(AcmeContext context, AcmeConfig config, string host, CancellationToken cancellationToken)
    {
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        return storage is null
            ? AcmeCached<X509Certificate2>.Failed(error ?? "")
            : await context.Runtime.Cache.GetAsync(AcmeReservedWords.CertKeyKeyPrefix + host, storage, Deserialize, cancellationToken);
    }

    public static AcmeCertKey? Decode(string text)
    {
        var json = AcmeJson.TryParse(text);
        return AcmeJson.Text(json, "cert") is { } cert ? new AcmeCertKey(cert, AcmeJson.Text(json, "key")) : null;
    }

    private static async Task<(AcmeCertKey? CertKey, string? Error)> LoadFromStorageAsync(AcmeContext context, AcmeConfig config, string host, CancellationToken cancellationToken)
    {
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            return (null, error);
        }

        var read = await storage.GetAsync(AcmeReservedWords.CertKeyKeyPrefix + host, cancellationToken);
        return read.Value is { } text ? (Decode(text), null) : (null, read.Error);
    }

    private static AcmeCached<X509Certificate2> Deserialize(string text)
    {
        if (Decode(text) is not { Key: { } key } certKey)
        {
            return AcmeCached<X509Certificate2>.Failed("key or cert found in storage");
        }

        try
        {
            using var ephemeral = X509Certificate2.CreateFromPem(certKey.Cert, key);
            return new AcmeCached<X509Certificate2>(X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pkcs12), null), null);
        }
        catch (CryptographicException exception)
        {
            return AcmeCached<X509Certificate2>.Failed(exception.Message);
        }
    }

    private static JsonArray Tags() => new(JsonValue.Create(ManagedTag));
}
