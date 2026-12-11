using System.Data.Common;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Sessions;
using WoodRun.Pdk.Consumers;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionDatabaseStorage(ISessionStore? store, CredentialIndex declared, ILogger logger)
{
    private const string CreateUnsupported = "cannot create 'sessions' entities when not using a database";
    private const string UpdateUnsupported = "cannot update 'sessions' entities when not using a database";
    private const string RemoveUnsupported = "cannot remove 'sessions' entities when not using a database";

    public async ValueTask<(string? Data, string? Error)> GetAsync(string key, CancellationToken cancellationToken)
    {
        var (row, error) = await FindAsync(key, cancellationToken);
        return (row?.Data, error);
    }

    public async ValueTask<string?> SetAsync(SessionStorageWrite write, CancellationToken cancellationToken)
    {
        var (inserted, error) = await InsertAsync(write, cancellationToken);
        if (inserted is not null && await InsertMetadataAsync(inserted, write, cancellationToken) is { } metadataError)
        {
            return metadataError;
        }

        if (write.OldKey is { } oldKey)
        {
            await RetireAsync(oldKey, write, cancellationToken);
        }

        return error;
    }

    public void SetInBackground(SessionStorageWrite write) => _ = SetLoggedAsync(write);

    public async ValueTask<(bool Deleted, string? Error)> DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var (row, error) = await FindAsync(key, cancellationToken);
        if (row is null)
        {
            return (false, error);
        }

        var deleteError = store is null ? RemoveUnsupported : await GuardAsync(store.DeleteAsync(row.Id, cancellationToken));
        return (deleteError is null, deleteError);
    }

    private async Task SetLoggedAsync(SessionStorageWrite write)
    {
        if (await SetAsync(write, CancellationToken.None) is { } error)
        {
            SessionLog.StorageNotice(logger, error);
        }
    }

    private async ValueTask<(SessionRecord? Row, string? Error)> FindAsync(string key, CancellationToken cancellationToken)
    {
        if (store is null)
        {
            return (declared.Find(key) is { } row ? new SessionRecord(row.Id, key, null, Text(row, SessionsSchema.DataField)) : null, null);
        }

        try
        {
            return (await store.FindAsync(key, cancellationToken), null);
        }
        catch (Exception exception) when (IsStoreFailure(exception))
        {
            return (null, exception.Message);
        }
    }

    private async ValueTask<(SessionRecord? Row, string? Error)> InsertAsync(SessionStorageWrite write, CancellationToken cancellationToken)
    {
        if (store is null)
        {
            return (null, CreateUnsupported);
        }

        try
        {
            return (await store.InsertAsync(write.Key, write.Value, write.CurrentTime + (long)write.Ttl, write.Ttl, cancellationToken), null);
        }
        catch (Exception exception) when (IsStoreFailure(exception))
        {
            return (null, exception.Message);
        }
    }

    private async ValueTask<string?> InsertMetadataAsync(SessionRecord inserted, SessionStorageWrite write, CancellationToken cancellationToken)
    {
        foreach (var (audience, subject) in write.Metadata ?? [])
        {
            var metadata = new SessionMetadata(inserted.Id, inserted.SessionId, audience, subject);
            if (await GuardAsync(store!.InsertMetadataAsync(metadata, cancellationToken)) is { } error)
            {
                await GuardAsync(store!.DeleteAsync(inserted.Id, cancellationToken));
                return error;
            }
        }

        return null;
    }

    private async ValueTask RetireAsync(string oldKey, SessionStorageWrite write, CancellationToken cancellationToken)
    {
        var (old, error) = await FindAsync(oldKey, cancellationToken);
        if (error is not null || old is null)
        {
            Notice(error);
            return;
        }

        if (store is null)
        {
            Notice(write.Remember ? RemoveUnsupported : UpdateUnsupported);
            return;
        }

        Notice(write.Remember
            ? await GuardAsync(store.DeleteAsync(old.Id, cancellationToken))
            : await GuardAsync(store.ExpireAsync(old.Id, write.CurrentTime + (long)write.StaleTtl, write.StaleTtl, cancellationToken)));
    }

    private void Notice(string? error)
    {
        if (error is not null)
        {
            SessionLog.StorageNotice(logger, error);
        }
    }

    private static async ValueTask<string?> GuardAsync(Task operation)
    {
        try
        {
            await operation;
            return null;
        }
        catch (Exception exception) when (IsStoreFailure(exception))
        {
            return exception.Message;
        }
    }

    private static bool IsStoreFailure(Exception exception) =>
        exception is DbException or IOException or TimeoutException or System.Net.Sockets.SocketException;

    private static string? Text(Pdk.Context.Credential row, string field) =>
        row.Json.TryGetProperty(field, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() : null;
}
