using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionAccessSteps(SessionDatabaseStorage? storage, ILogger logger)
{
    private const double RenewalShare = 0.75;

    public async ValueTask<SessionOpenResult> OpenAsync(SessionState session, PluginContext context)
    {
        var opened = await OpenOneAsync(session, context, remember: false, metaOnly: false);
        if (opened.Ok || opened.AudienceError || !session.Settings.Remember)
        {
            return opened;
        }

        if (!(await OpenOneAsync(session, context, remember: true, metaOnly: false)).Ok)
        {
            return opened;
        }

        if (await SaveOneAsync(session, context, remember: true, status: null) is { } rememberError)
        {
            return SessionOpenResult.Fail(rememberError);
        }

        session.Status = SessionStatus.New;
        session.Meta = null;
        return await SaveOneAsync(session, context, remember: false, SessionStatus.Open) is { } error
            ? SessionOpenResult.Fail(error)
            : SessionOpenResult.Opened;
    }

    public async ValueTask<string?> RefreshAsync(SessionState session, PluginContext context)
    {
        var settings = session.Settings;
        var meta = session.Meta!;
        var rollingElapsed = meta.Timestamp - meta.CreationTime - meta.RollingOffset;
        if (settings.RollingTimeout > 0 && rollingElapsed > Math.Ceiling(settings.RollingTimeout * RenewalShare))
        {
            return await SaveOneAsync(session, context, remember: false, status: null);
        }

        if (settings.IdlingTimeout > 0 && rollingElapsed - meta.IdlingOffset > SessionSettings.TouchThreshold)
        {
            var headers = context.Http.Response.Headers;
            headers.SetCookie = SessionCookieUpdates.Touch(session, headers.SetCookie);
        }

        return null;
    }

    public async ValueTask<string?> LogoutAsync(SessionState session, PluginContext context)
    {
        if (session.Data.Count == 1)
        {
            return await DestroyAsync(session, context);
        }

        session.Data.RemoveCurrent();
        if (await SaveOneAsync(session, context, remember: false, SessionStatus.Closed) is { } error)
        {
            return error;
        }

        if (session.ShouldRemember)
        {
            if (session.RememberMeta is null)
            {
                await OpenOneAsync(session, context, remember: true, metaOnly: true);
            }

            if (await SaveOneAsync(session, context, remember: true, status: null) is { } rememberError)
            {
                SessionLog.RememberFailed(logger, rememberError);
            }
        }

        return null;
    }

    private async ValueTask<string?> DestroyAsync(SessionState session, PluginContext context)
    {
        if (await DestroyOneAsync(session, context, remember: false) is { } error)
        {
            return error;
        }

        if (!session.ShouldRemember)
        {
            return null;
        }

        if (session.RememberMeta is null && !(await OpenOneAsync(session, context, remember: true, metaOnly: true)).Ok)
        {
            return null;
        }

        return await DestroyOneAsync(session, context, remember: true);
    }

    private async ValueTask<SessionOpenResult> OpenOneAsync(SessionState session, PluginContext context, bool remember, bool metaOnly)
    {
        var headers = context.Http.Request.Headers;
        if (SessionCookies.Find(headers, session.Settings.CookieNameFor(remember)) is not { } cookie)
        {
            return SessionOpenResult.Fail(SessionErrors.MissingCookie);
        }

        var (opening, error) = SessionHeaderReader.Read(session, cookie, remember);
        if (opening is null)
        {
            return SessionOpenResult.Fail(error!);
        }

        string? stored = null;
        if (opening.StorageKey is { } key)
        {
            var (data, loadError) = await storage!.GetAsync(key, context.Http.RequestAborted);
            if (data is null)
            {
                return SessionOpenResult.Fail(SessionErrors.With(loadError, SessionErrors.UnableToLoad));
            }

            stored = data;
        }

        return SessionPayloadReader.Finish(session, headers, opening, stored, metaOnly);
    }

    private async ValueTask<string?> SaveOneAsync(SessionState session, PluginContext context, bool remember, SessionStatus? status)
    {
        var headers = context.Http.Response.Headers;
        var (save, error) = SessionWriter.Prepare(session, headers.SetCookie, remember);
        if (save is null)
        {
            return error;
        }

        if (save.StorageWrite is { } write && await storage!.SetAsync(write, context.Http.RequestAborted) is { } storeError)
        {
            return SessionErrors.With(storeError, SessionErrors.UnableToStore);
        }

        SessionWriter.Commit(session, headers, save, status);
        return null;
    }

    private async ValueTask<string?> DestroyOneAsync(SessionState session, PluginContext context, bool remember)
    {
        var headers = context.Http.Response.Headers;
        var (destroy, error) = SessionCookieUpdates.Destroy(session, headers.SetCookie, remember);
        if (destroy is null)
        {
            return error;
        }

        if (destroy.StorageKey is { } key)
        {
            var (deleted, deleteError) = await storage!.DeleteAsync(key, context.Http.RequestAborted);
            if (!deleted)
            {
                return SessionErrors.With(deleteError, SessionErrors.UnableToDestroy);
            }
        }

        headers.SetCookie = destroy.Cookies;
        session.Status = SessionStatus.Closed;
        return null;
    }
}
