using System.Buffers.Text;
using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionCookieUpdates
{
    public static (SessionDestroy? Destroy, string? Error) Destroy(SessionState session, StringValues cookies, bool remember)
    {
        var settings = session.Settings;
        var name = settings.CookieNameFor(remember);
        var meta = session.MetaFor(remember);
        var chunks = 1;
        if (!settings.UsesStorage && meta is not null)
        {
            if (SessionLayout.CookieChunks(name.Length, meta.DataSize) is not { } count)
            {
                return (null, "cookie size limit exceeded");
            }

            chunks = count;
        }

        cookies = SessionCookies.Merge(cookies, name, string.Concat(name, "=", settings.CookieFlags, SessionCookieBuilder.ExpireFlags));
        for (var chunk = 2; chunk <= chunks; chunk++)
        {
            var chunkName = SessionPayloadReader.ChunkName(name, chunk);
            cookies = SessionCookies.Merge(cookies, chunkName, string.Concat(chunkName, "=", settings.CookieFlags, SessionCookieBuilder.ExpireFlags));
        }

        var key = settings.UsesStorage && meta is not null ? Base64Url.EncodeToString(meta.Sid) : null;
        return (new SessionDestroy(cookies, key), null);
    }

    public static StringValues Touch(SessionState session, StringValues cookies)
    {
        var meta = session.Meta!;
        var settings = session.Settings;
        var idlingOffset = Math.Min(session.Now - meta.CreationTime - meta.RollingOffset, SessionLayout.MaxIdlingOffset);
        var header = meta.Header.AsSpan(0, SessionLayout.HeaderSize).ToArray();
        SessionLayout.Write(header, SessionLayout.IdlingOffsetOffset, SessionLayout.IdlingOffsetSize, idlingOffset);
        settings.Keys.Mac(meta.Sid, header.AsSpan(0, SessionLayout.MacOffset), header.AsSpan(SessionLayout.MacOffset, SessionLayout.MacSize));
        session.Meta = meta with { IdlingOffset = idlingOffset, Header = header };
        var encoded = Base64Url.EncodeToString(header);
        var value = settings.UsesStorage ? encoded : string.Concat(encoded, meta.InitialChunk);
        return SessionCookies.Merge(cookies, settings.CookieName, string.Concat(settings.CookieName, "=", value, settings.CookieFlags));
    }
}
