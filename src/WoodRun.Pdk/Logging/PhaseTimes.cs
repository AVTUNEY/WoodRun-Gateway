namespace WoodRun.Pdk.Logging;

public sealed class PhaseTimes
{
    public long? RewriteStart { get; private set; }

    public long? RewriteEndedAt { get; private set; }

    public long? AccessStart { get; private set; }

    public long? AccessEndedAt { get; private set; }

    public long? HeaderFilterStart { get; private set; }

    public long? HeaderFilterEndedAt { get; private set; }

    public long? BodyFilterStart { get; private set; }

    public long? BodyFilterEndedAt { get; private set; }

    public long? PrereadStart { get; private set; }

    public long? PrereadEndedAt { get; private set; }

    public long? RewriteTime => RewriteEndedAt - RewriteStart;

    public long? AccessTime => AccessEndedAt - AccessStart;

    public long? HeaderFilterTime => HeaderFilterEndedAt - HeaderFilterStart;

    public long? BodyFilterTime => BodyFilterEndedAt - BodyFilterStart;

    public long? PrereadTime => PrereadEndedAt - PrereadStart;

    internal void StartRewrite(long now) => RewriteStart ??= now;

    internal void EndRewrite(long now) => RewriteEndedAt = now;

    internal void StartAccess(long now)
    {
        if (AccessStart is not null)
        {
            return;
        }

        AccessStart = now;
        EndRewriteIfOpen(now);
    }

    internal void EndAccess(long now) => AccessEndedAt = now;

    internal void StartHeaderFilter(long now)
    {
        if (HeaderFilterStart is not null)
        {
            return;
        }

        HeaderFilterStart = now;
        EndRewriteIfOpen(AccessStart ?? now);
        if (AccessStart is not null)
        {
            AccessEndedAt ??= now;
        }
    }

    internal void EndHeaderFilter(long now)
    {
        HeaderFilterEndedAt = now;
        BodyFilterStart ??= now;
    }

    internal void EndBodyFilter(long now)
    {
        BodyFilterStart ??= now;
        BodyFilterEndedAt = now;
    }

    internal void StartPreread(long now) => PrereadStart ??= now;

    internal void EndPreread(long now) => PrereadEndedAt = now;

    private void EndRewriteIfOpen(long now)
    {
        if (RewriteStart is not null)
        {
            RewriteEndedAt ??= now;
        }
    }
}
