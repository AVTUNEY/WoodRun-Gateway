using System.Diagnostics;

namespace WoodRun.Proxy.Streams;

internal static class StreamLogs
{
    public static void Fill(StreamSession session, long started)
    {
        var log = session.Context.Log;
        var counters = session.Counters;
        log.ClientReceived = counters.ClientReceived;
        log.ClientSent = counters.ClientSent;
        log.UpstreamReceived = counters.UpstreamReceived;
        log.UpstreamSent = counters.UpstreamSent;
        log.UpstreamAttempts = counters.UpstreamAttempts;
        log.UpstreamConnected = counters.UpstreamConnected;
        log.RouteMatched = session.Match is not null;
        log.Tries = session.Match is not null || session.Tries.Tries.Count > 0 ? session.Tries.Tries : null;
        log.GatewayLatency = (long)Stopwatch.GetElapsedTime(started, session.ConnectedAt == 0 ? Stopwatch.GetTimestamp() : session.ConnectedAt).TotalMilliseconds;
        log.SessionMilliseconds = Math.Round(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }
}
