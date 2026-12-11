using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Streams;

internal static class StreamPluginRun
{
    private const int UnexpectedErrorStatus = 500;

    public static async ValueTask PrereadAsync(StreamSession session, StreamPluginStep[] steps)
    {
        session.Collected = steps;
        session.CollectedCount = steps.Length;
        var phases = session.Context.Log.Phases;
        phases.StartPreread(Now(session));
        await RunPrereadAsync(session, steps);
        phases.EndPreread(Now(session));
    }

    private static long Now(StreamSession session) => session.Time.GetUtcNow().ToUnixTimeMilliseconds();

    private static async ValueTask RunPrereadAsync(StreamSession session, StreamPluginStep[] steps)
    {
        foreach (var step in steps)
        {
            if (step.Preread is not { } preread)
            {
                continue;
            }

            try
            {
                await preread.PrereadAsync(session.Context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                StreamProxyLog.PluginFailed(session.Logger, step.Name, exception);
                session.Context.Exit(UnexpectedErrorStatus);
            }

            if (session.Context.Exited)
            {
                session.Context.Exit(UnexpectedErrorStatus);
                return;
            }
        }
    }

    public static void Log(StreamSession session, StreamPluginStep[] globals)
    {
        var steps = session.Match is null ? globals : session.Collected;
        var count = session.Match is null ? globals.Length : session.CollectedCount;
        for (var index = 0; index < count; index++)
        {
            if (steps[index].Log is not IStreamLogPhase log)
            {
                continue;
            }

            try
            {
                log.Log(session.Context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                StreamProxyLog.PluginFailed(session.Logger, steps[index].Name, exception);
            }
        }
    }
}
