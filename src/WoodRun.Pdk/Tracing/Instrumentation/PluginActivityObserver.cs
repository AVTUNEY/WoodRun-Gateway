using System.Diagnostics;
using System.Globalization;

namespace WoodRun.Pdk.Tracing.Instrumentation;

internal sealed class PluginActivityObserver : IDisposable
{
    private const string HttpSource = "System.Net.Http";
    private const string PostgresSource = "Npgsql";
    private readonly AsyncLocal<TraceInvocation?> _current;
    private readonly ActivityListener _listener;
    private readonly string _key = Guid.NewGuid().ToString("N");

    public PluginActivityObserver(TraceOptions options, AsyncLocal<TraceInvocation?> current)
    {
        _current = current;
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == HttpSource && options.Enabled("http_client") || source.Name == PostgresSource && options.Enabled("db_query"),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => Sample(),
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => Sample(),
            ActivityStarted = Started,
            ActivityStopped = Stopped,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose() => _listener.Dispose();

    private ActivitySamplingResult Sample() => _current.Value is { Finished: false } ? ActivitySamplingResult.AllData : ActivitySamplingResult.None;

    private void Started(Activity activity)
    {
        if (_current.Value is { Finished: false } invocation)
        {
            activity.SetCustomProperty(_key, invocation);
        }
    }

    private static string? RedactQuery(string? url)
    {
        var query = url?.IndexOf('?', StringComparison.Ordinal) ?? -1;
        return query < 0 || url!.AsSpan(query).SequenceEqual("?*") ? url : string.Concat(url.AsSpan(0, query), "?*");
    }

    private void Stopped(Activity activity)
    {
        if (activity.GetCustomProperty(_key) is not TraceInvocation { Finished: false } invocation)
        {
            return;
        }

        var database = activity.Source.Name == PostgresSource;
        var start = (activity.StartTimeUtc.Ticks - DateTime.UnixEpoch.Ticks) * 100;
        var span = invocation.Request.Add(database ? "woodrun.database.query" : "woodrun.internal.request", database ? 1 : 3, TraceIds.NewSpanId(), invocation.ParentId, start);
        if (database)
        {
            span.Set("db.system", "postgres");
            span.Set("db.statement", activity.GetTagItem("db.query.text") as string ?? activity.GetTagItem("db.statement") as string);
        }
        else
        {
            span.Set("http.method", activity.GetTagItem("http.request.method") as string);
            span.Set("http.url", RedactQuery(activity.GetTagItem("url.full") as string));
            span.Set("http.flavor", activity.GetTagItem("network.protocol.version") as string ?? "1.1");
            if (activity.GetTagItem("http.response.status_code") is int status)
            {
                span.Set("http.status_code", status);
            }
        }

        span.Error = activity.StatusDescription ?? Convert.ToString(activity.GetTagItem("error.type"), CultureInfo.InvariantCulture);
        span.Error = string.IsNullOrEmpty(span.Error) ? null : span.Error;
        span.Finish(start + activity.Duration.Ticks * 100);
    }
}
