namespace WoodRun.Pdk.Redis;

public sealed record RedisReply(string? Text, long? Number, IReadOnlyList<RedisReply>? Items, string? Error)
{
    public static RedisReply Null { get; } = new(null, null, null, null);

    public bool IsError => Error is not null;
}
