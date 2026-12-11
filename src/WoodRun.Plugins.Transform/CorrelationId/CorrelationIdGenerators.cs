using System.Globalization;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Transform.CorrelationId;

internal sealed class CorrelationIdGenerators(TimeProvider time)
{
    public const string Uuid = "uuid";
    public const string UuidCounter = "uuid#counter";
    public const string Tracker = "tracker";

    private static readonly object _connectionRequestsKey = new();

    private readonly string _processUuid = Guid.NewGuid().ToString();
    private long _counter;

    public string Next(string generator, HttpContext context) => generator switch
    {
        Uuid => Guid.NewGuid().ToString(),
        Tracker => TrackerId(context),
        _ => string.Concat(_processUuid, "#", Interlocked.Increment(ref _counter).ToString(CultureInfo.InvariantCulture)),
    };

    private string TrackerId(HttpContext context)
    {
        var connection = context.Connection;
        var seconds = time.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{connection.LocalIpAddress}-{connection.LocalPort}-{Environment.ProcessId}-{connection.Id}-{ConnectionRequests(context)}-{seconds:0.000}");
    }

    private static int ConnectionRequests(HttpContext context)
    {
        if (context.Features.Get<IConnectionItemsFeature>()?.Items is not { } items)
        {
            return 1;
        }

        var count = items.TryGetValue(_connectionRequestsKey, out var existing) && existing is int previous ? previous + 1 : 1;
        items[_connectionRequestsKey] = count;
        return count;
    }
}
