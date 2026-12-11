using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionHeaderFilterSteps(SessionDatabaseStorage? storage, ILogger logger)
{
    public void Open(SessionState session, PluginContext context)
    {
        var opened = OpenOne(session, context, remember: false, metaOnly: false);
        if (opened.Ok || opened.AudienceError || !session.Settings.Remember)
        {
            return;
        }

        if (!OpenOne(session, context, remember: true, metaOnly: false).Ok || SaveOne(session, context, remember: true, status: null) is not null)
        {
            return;
        }

        session.Status = SessionStatus.New;
        session.Meta = null;
        SaveOne(session, context, remember: false, SessionStatus.Open);
    }

    public string? Save(SessionState session, PluginContext context)
    {
        if (SaveOne(session, context, remember: false, status: null) is { } error)
        {
            return error;
        }

        if (session.ShouldRemember)
        {
            if (session.RememberMeta is null)
            {
                OpenOne(session, context, remember: true, metaOnly: true);
            }

            if (SaveOne(session, context, remember: true, status: null) is { } rememberError)
            {
                SessionLog.RememberFailed(logger, rememberError);
            }
        }

        return null;
    }

    private static SessionOpenResult OpenOne(SessionState session, PluginContext context, bool remember, bool metaOnly)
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

        return opening.NeedsStorage
            ? SessionOpenResult.Fail(SessionErrors.UnableToLoad)
            : SessionPayloadReader.Finish(session, headers, opening, stored: null, metaOnly);
    }

    private string? SaveOne(SessionState session, PluginContext context, bool remember, SessionStatus? status)
    {
        var headers = context.Http.Response.Headers;
        var (save, error) = SessionWriter.Prepare(session, headers.SetCookie, remember);
        if (save is null)
        {
            return error;
        }

        if (save.StorageWrite is { } write)
        {
            storage!.SetInBackground(write);
        }

        SessionWriter.Commit(session, headers, save, status);
        return null;
    }
}
