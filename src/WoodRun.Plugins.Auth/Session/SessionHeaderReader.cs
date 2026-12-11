using System.Buffers.Text;
using System.Security.Cryptography;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionHeaderReader
{
    public static (SessionOpening? Opening, string? Error) Read(SessionState session, string cookie, bool remember)
    {
        if (cookie.Length < SessionLayout.EncodedHeaderSize)
        {
            return (null, "invalid session header");
        }

        var header = new byte[SessionLayout.HeaderSize];
        if (!Base64Url.TryDecodeFromChars(cookie.AsSpan(0, SessionLayout.EncodedHeaderSize), header, out var written) || written != SessionLayout.HeaderSize)
        {
            return (null, "unable to base64url decode session header");
        }

        if (header[0] != SessionLayout.CookieType)
        {
            return (null, "invalid session cookie type");
        }

        var flags = (int)SessionLayout.Read(header, SessionLayout.FlagsOffset, SessionLayout.FlagsSize);
        if (((flags & SessionLayout.FlagStorage) != 0) != session.Settings.UsesStorage)
        {
            return (null, "invalid session flags");
        }

        var opening = new SessionOpening
        {
            Remember = remember,
            Cookie = cookie,
            Header = header,
            Flags = flags,
            CreationTime = SessionLayout.Read(header, SessionLayout.CreationTimeOffset, SessionLayout.CreationTimeSize),
            RollingOffset = SessionLayout.Read(header, SessionLayout.RollingOffsetOffset, SessionLayout.RollingOffsetSize),
            DataSize = SessionLayout.Read(header, SessionLayout.DataSizeOffset, SessionLayout.DataSizeSize),
            IdlingOffset = SessionLayout.Read(header, SessionLayout.IdlingOffsetOffset, SessionLayout.IdlingOffsetSize),
        };
        var error = TimeoutError(session, opening) ?? MacError(session, opening);
        return error is null ? (Keyed(session, opening), null) : (null, error);
    }

    private static SessionOpening Keyed(SessionState session, SessionOpening opening) =>
        session.Settings.UsesStorage ? opening with { StorageKey = Base64Url.EncodeToString(opening.Sid) } : opening;

    private static string? TimeoutError(SessionState session, SessionOpening opening)
    {
        var settings = session.Settings;
        var absoluteElapsed = session.Now - opening.CreationTime;
        if (absoluteElapsed > SessionLayout.MaxRollingOffset)
        {
            return "session lifetime exceeded";
        }

        var rollingElapsed = absoluteElapsed - opening.RollingOffset;
        if (opening.Remember)
        {
            return Exceeded(settings.RememberAbsoluteTimeout, absoluteElapsed) ? "session remember absolute timeout exceeded"
                : Exceeded(settings.RememberRollingTimeout, rollingElapsed) ? "session remember rolling timeout exceeded"
                : opening.IdlingOffset != 0 ? "invalid session idling offset"
                : null;
        }

        return Exceeded(settings.AbsoluteTimeout, absoluteElapsed) ? "session absolute timeout exceeded"
            : Exceeded(settings.RollingTimeout, rollingElapsed) ? "session rolling timeout exceeded"
            : Exceeded(settings.IdlingTimeout, rollingElapsed - opening.IdlingOffset) ? "session idling timeout exceeded"
            : null;
    }

    private static bool Exceeded(double timeout, long elapsed) => timeout != 0 && elapsed > timeout;

    private static string? MacError(SessionState session, SessionOpening opening)
    {
        Span<byte> expected = stackalloc byte[SessionLayout.MacSize];
        session.Settings.Keys.Mac(opening.Sid, opening.Header.AsSpan(0, SessionLayout.MacOffset), expected);
        return CryptographicOperations.FixedTimeEquals(expected, opening.Header.AsSpan(SessionLayout.MacOffset, SessionLayout.MacSize))
            ? null
            : "invalid session message authentication code";
    }
}
