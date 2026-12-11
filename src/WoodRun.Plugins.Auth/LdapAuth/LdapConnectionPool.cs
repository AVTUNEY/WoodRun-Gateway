using System.Collections.Concurrent;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapConnectionPool(TimeProvider time)
{
    private const int PoolSize = 30;
    private const double DefaultKeepaliveMilliseconds = 60000;
    private const double MillisecondsPerSecond = 1000;

    private readonly ConcurrentDictionary<string, ConcurrentStack<LdapConnection>> _pools = new(StringComparer.Ordinal);

    public LdapConnection? Take(string key)
    {
        if (!_pools.TryGetValue(key, out var pool))
        {
            return null;
        }

        while (pool.TryPop(out var connection))
        {
            if (time.GetTimestamp() < connection.IdleUntil && !connection.HasPendingInput())
            {
                return connection;
            }

            connection.Dispose();
        }

        return null;
    }

    public void Return(string key, LdapConnection connection, double? keepaliveMilliseconds)
    {
        var pool = _pools.GetOrAdd(key, static _ => new ConcurrentStack<LdapConnection>());
        if (pool.Count >= PoolSize)
        {
            connection.Dispose();
            return;
        }

        connection.IdleUntil = IdleDeadline(keepaliveMilliseconds ?? DefaultKeepaliveMilliseconds);
        pool.Push(connection);
    }

    private long IdleDeadline(double keepaliveMilliseconds)
    {
        var milliseconds = (long)keepaliveMilliseconds;
        if (milliseconds <= 0)
        {
            return long.MaxValue;
        }

        return time.GetTimestamp() + (long)(milliseconds * (time.TimestampFrequency / MillisecondsPerSecond));
    }
}
