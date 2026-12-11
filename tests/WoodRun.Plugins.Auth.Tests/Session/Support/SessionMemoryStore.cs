using System.Collections.Concurrent;
using WoodRun.Core.Sessions;

namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal sealed class SessionMemoryStore(SessionClock clock) : ISessionStore
{
    private readonly ConcurrentDictionary<string, (SessionRecord Row, long ExpiresAt)> _rows = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<SessionMetadata> _metadata = new();

    public int Count => _rows.Count;

    public Task<SessionRecord?> FindAsync(string sessionId, CancellationToken cancellationToken)
    {
        foreach (var (row, expiresAt) in _rows.Values)
        {
            if (row.SessionId == sessionId && expiresAt >= clock.Seconds)
            {
                return Task.FromResult<SessionRecord?>(row);
            }
        }

        return Task.FromResult<SessionRecord?>(null);
    }

    public Task<SessionRecord> InsertAsync(string sessionId, string data, long expires, double ttl, CancellationToken cancellationToken)
    {
        var row = new SessionRecord(Guid.NewGuid().ToString(), sessionId, expires, data);
        _rows[row.Id] = (row, clock.Seconds + (long)ttl);
        return Task.FromResult(row);
    }

    public Task InsertMetadataAsync(SessionMetadata metadata, CancellationToken cancellationToken)
    {
        _metadata.Enqueue(metadata);
        return Task.CompletedTask;
    }

    public Task ExpireAsync(string id, long expires, double ttl, CancellationToken cancellationToken)
    {
        if (_rows.TryGetValue(id, out var existing))
        {
            _rows[id] = (existing.Row with { Expires = expires }, clock.Seconds + (long)ttl);
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
    {
        _rows.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SessionMetadata>> FindMetadataAsync(string audience, string subject, CancellationToken cancellationToken)
    {
        var live = _metadata.Where(metadata => _rows.ContainsKey(metadata.SessionRowId) && metadata.Audience == audience && metadata.Subject == subject);
        return Task.FromResult<IReadOnlyList<SessionMetadata>>([.. live]);
    }
}
