using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionPlugin(SessionConfig config, SessionSettings settings, SessionDatabaseStorage? storage, TimeProvider time, ILogger logger)
    : IPluginHandler, IAccessPhase, IHeaderFilterPhase
{
    private const int LogoutStatus = 200;

    private readonly SessionAccessSteps _access = new(storage, logger);
    private readonly SessionHeaderFilterSteps _headerFilter = new(storage, logger);

    public async ValueTask AccessAsync(PluginContext context)
    {
        var session = new SessionState(settings, time);
        var opened = await _access.OpenAsync(session, context);
        if (!opened.Ok)
        {
            SessionLog.NotPresent(logger, opened.Error);
            return;
        }

        if (await SessionLogout.IsRequestedAsync(context, config))
        {
            LogoutFailed(await _access.LogoutAsync(session, context));
            context.Response.Exit(LogoutStatus);
            return;
        }

        var data = session.Data;
        if (data.ConsumerId is not { } consumerId || context.Client.LoadConsumer(consumerId) is not { } consumer)
        {
            LogoutFailed(await _access.LogoutAsync(session, context));
            return;
        }

        if (await _access.RefreshAsync(session, context) is { } refreshError)
        {
            SessionLog.RefreshFailed(logger, refreshError);
        }

        SessionPropertyHeaders.SetRequestHeaders(context, session);
        SessionPropertyHeaders.SetResponseHeaders(context, session);
        context.SetPluginState(this, session);
        SessionAuthentication.Apply(context, consumer, data.CredentialId, data.Groups);
    }

    public void HeaderFilter(PluginContext context)
    {
        if (context.Client.Credential is not { } credential)
        {
            return;
        }

        var consumer = context.Client.Consumer;
        var session = context.GetPluginState<SessionState>(this);
        if (session is not null && session.Data.CredentialId == credential.Id && session.Data.ConsumerId == consumer?.Id)
        {
            return;
        }

        if (consumer is null)
        {
            return;
        }

        if (session is null)
        {
            session = new SessionState(settings, time);
            _headerFilter.Open(session, context);
        }

        var groups = context.Shared.TryGetValue(SessionAuthentication.AuthenticatedGroupsKey, out var shared) ? shared as IReadOnlyList<string> : null;
        session.Data.SetData(consumer.Id, credential.Id, groups);
        session.Data.Subject = consumer.Username ?? consumer.CustomId ?? consumer.Id;
        if (_headerFilter.Save(session, context) is { } error)
        {
            SessionLog.SaveFailed(logger, error);
        }

        if (session.Status == SessionStatus.Open)
        {
            SessionPropertyHeaders.SetResponseHeaders(context, session);
        }
    }

    private void LogoutFailed(string? error)
    {
        if (error is not null)
        {
            SessionLog.LogoutFailed(logger, error);
        }
    }
}
