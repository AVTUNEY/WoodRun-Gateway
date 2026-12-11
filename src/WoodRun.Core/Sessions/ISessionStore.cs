namespace WoodRun.Core.Sessions;

public interface ISessionStore
{
    Task<SessionRecord?> FindAsync(string sessionId, CancellationToken cancellationToken);

    Task<SessionRecord> InsertAsync(string sessionId, string data, long expires, double ttl, CancellationToken cancellationToken);

    Task InsertMetadataAsync(SessionMetadata metadata, CancellationToken cancellationToken);

    Task ExpireAsync(string id, long expires, double ttl, CancellationToken cancellationToken);

    Task DeleteAsync(string id, CancellationToken cancellationToken);

    Task<IReadOnlyList<SessionMetadata>> FindMetadataAsync(string audience, string subject, CancellationToken cancellationToken);
}
