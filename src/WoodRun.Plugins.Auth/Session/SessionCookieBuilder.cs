using System.Globalization;
using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionCookieBuilder(SessionSettings settings, string name, bool remember, long creationTime)
{
    public const string ExpireFlags = "; Expires=Thu, 01 Jan 1970 00:00:01 GMT; Max-Age=0";

    private const string HttpDateFormat = "R";

    private readonly string _flags = remember ? string.Concat(settings.CookieFlags, RememberFlags(settings, creationTime)) : settings.CookieFlags;

    public (StringValues Cookies, string? InitialChunk) Build(StringValues cookies, string header, string payload, int chunks)
    {
        if (chunks == 1)
        {
            var value = settings.UsesStorage ? header : string.Concat(header, payload);
            return (SessionCookies.Merge(cookies, name, string.Concat(name, "=", value, _flags)), settings.UsesStorage ? null : payload);
        }

        var position = SessionLayout.MaxCookieSize - SessionLayout.EncodedHeaderSize - name.Length - 1;
        var initialChunk = payload[..Math.Min(position, payload.Length)];
        cookies = SessionCookies.Merge(cookies, name, string.Concat(name, "=", header, initialChunk, _flags));
        for (var chunk = 2; chunk <= chunks; chunk++)
        {
            var chunkName = SessionPayloadReader.ChunkName(name, chunk);
            var size = Math.Min(SessionLayout.MaxCookieSize - name.Length - 2, Math.Max(0, payload.Length - position));
            var part = payload.Substring(Math.Min(position, payload.Length), size);
            position += size;
            cookies = SessionCookies.Merge(cookies, chunkName, string.Concat(chunkName, "=", part, _flags));
        }

        return (cookies, initialChunk);
    }

    public StringValues ExpireExtraChunks(StringValues cookies, long? oldDataSize, int chunks)
    {
        if (oldDataSize is not { } dataSize || SessionLayout.CookieChunks(name.Length, dataSize) is not { } oldChunks)
        {
            return cookies;
        }

        for (var chunk = chunks + 1; chunk <= oldChunks; chunk++)
        {
            var chunkName = SessionPayloadReader.ChunkName(name, chunk);
            cookies = SessionCookies.Merge(cookies, chunkName, string.Concat(chunkName, "=", settings.CookieFlags, ExpireFlags));
        }

        return cookies;
    }

    private static string RememberFlags(SessionSettings settings, long creationTime)
    {
        var maxAge = settings.RememberRollingTimeout;
        maxAge = maxAge is 0 or > SessionLayout.MaxTtl ? SessionLayout.MaxTtl : maxAge;
        var seconds = (long)maxAge;
        var expires = DateTimeOffset.FromUnixTimeSeconds(creationTime + seconds).ToString(HttpDateFormat, CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture, $"; Expires={expires}; Max-Age={seconds}");
    }
}
