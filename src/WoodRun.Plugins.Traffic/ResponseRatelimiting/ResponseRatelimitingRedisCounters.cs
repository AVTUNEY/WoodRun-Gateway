using System.Globalization;
using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed class ResponseRatelimitingRedisCounters(RedisPool pool)
{
    public Task<long> UsageAsync(RedisSettings settings, string key, CancellationToken cancellationToken) =>
        pool.UseAsync(settings, async connection =>
        {
            var reply = Checked(await connection.SendAsync(["GET", key], cancellationToken));
            return reply.Text is { } text ? (long)double.Parse(text, CultureInfo.InvariantCulture) : 0;
        }, cancellationToken);

    public Task<bool> IncrementAsync(RedisSettings settings, IReadOnlyList<(string Key, long Expiration)> keys, long value, CancellationToken cancellationToken) =>
        pool.UseAsync(settings, async connection =>
        {
            var missing = new bool[keys.Count];
            for (var index = 0; index < keys.Count; index++)
            {
                var exists = Checked(await connection.SendAsync(["EXISTS", keys[index].Key], cancellationToken));
                missing[index] = exists.Number is null or 0;
            }

            var amount = value.ToString(CultureInfo.InvariantCulture);
            for (var index = 0; index < keys.Count; index++)
            {
                Checked(await connection.SendAsync(["INCRBY", keys[index].Key, amount], cancellationToken));
                if (missing[index])
                {
                    Checked(await connection.SendAsync(["EXPIRE", keys[index].Key, keys[index].Expiration.ToString(CultureInfo.InvariantCulture)], cancellationToken));
                }
            }

            return true;
        }, cancellationToken);

    private static RedisReply Checked(RedisReply reply) => reply.IsError ? throw new IOException(reply.Error) : reply;
}
