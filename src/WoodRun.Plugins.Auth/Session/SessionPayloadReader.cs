using System.Buffers.Text;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionPayloadReader
{
    public static SessionOpenResult Finish(SessionState session, IHeaderDictionary requestHeaders, SessionOpening opening, string? stored, bool metaOnly)
    {
        var (encoded, initialChunk, error) = opening.NeedsStorage ? FromStorage(stored) : FromCookies(session, requestHeaders, opening);
        if (encoded is null)
        {
            return SessionOpenResult.Fail(error!);
        }

        if (encoded.Length != opening.DataSize)
        {
            return SessionOpenResult.Fail("invalid session payload");
        }

        if (Decode(encoded) is not { } ciphertext)
        {
            return SessionOpenResult.Fail("unable to base64url decode session data");
        }

        Remember(session, opening, new SessionMeta
        {
            Timestamp = session.Now,
            Flags = opening.Flags,
            Sid = opening.Sid.ToArray(),
            CreationTime = opening.CreationTime,
            RollingOffset = opening.RollingOffset,
            DataSize = opening.DataSize,
            IdlingOffset = opening.IdlingOffset,
            Header = opening.Header,
            InitialChunk = initialChunk,
            Ciphertext = opening.NeedsStorage ? encoded : null,
        });
        return metaOnly ? SessionOpenResult.Opened : Decrypt(session, opening, ciphertext);
    }

    private static void Remember(SessionState session, SessionOpening opening, SessionMeta meta)
    {
        if (opening.Remember)
        {
            session.RememberMeta = meta;
            return;
        }

        session.Meta = meta;
    }

    private static SessionOpenResult Decrypt(SessionState session, SessionOpening opening, byte[] ciphertext)
    {
        var plaintext = new byte[ciphertext.Length];
        var header = opening.Header.AsSpan();
        var tag = header.Slice(SessionLayout.TagOffset, SessionLayout.TagSize);
        if (!session.Settings.Keys.TryDecrypt(opening.Sid, opening.Remember, ciphertext, header[..SessionLayout.TagOffset], tag, plaintext))
        {
            return SessionOpenResult.Fail("unable to decrypt session data");
        }

        if ((opening.Flags & SessionLayout.FlagDeflate) != 0)
        {
            if (SessionCompression.Inflate(plaintext) is not { } inflated)
            {
                return SessionOpenResult.Fail("unable to inflate session data");
            }

            plaintext = inflated;
        }

        if (SessionData.Parse(plaintext) is not { } data)
        {
            return SessionOpenResult.Fail("unable to json decode session data");
        }

        var found = data.SelectAudience(session.Settings.Audience);
        session.Data = data;
        session.Status = found ? SessionStatus.Open : SessionStatus.New;
        return found ? SessionOpenResult.Opened : SessionOpenResult.MissingAudience;
    }

    private static (string? Encoded, string? InitialChunk, string? Error) FromStorage(string? stored)
    {
        if (stored is null)
        {
            return (null, null, "unable to load session");
        }

        try
        {
            using var document = JsonDocument.Parse(stored);
            var root = document.RootElement;
            var ciphertext = root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0 && root[0].ValueKind == JsonValueKind.String ? root[0].GetString() : null;
            return ciphertext is null ? (null, null, "invalid session payload") : (ciphertext, null, null);
        }
        catch (JsonException)
        {
            return (null, null, "unable to json decode session");
        }
    }

    private static (string? Encoded, string? InitialChunk, string? Error) FromCookies(SessionState session, IHeaderDictionary requestHeaders, SessionOpening opening)
    {
        var name = session.Settings.CookieNameFor(opening.Remember);
        if (SessionLayout.CookieChunks(name.Length, opening.DataSize) is not { } chunks)
        {
            return (null, null, "cookie size limit exceeded");
        }

        var cookie = opening.Cookie;
        if (chunks == 1)
        {
            var tail = opening.DataSize == 0 ? cookie : cookie[(int)Math.Max(0, cookie.Length - opening.DataSize)..];
            return (tail, tail, null);
        }

        var initial = cookie[SessionLayout.EncodedHeaderSize..];
        var buffer = new StringBuilder(initial);
        for (var chunk = 2; chunk <= chunks; chunk++)
        {
            if (SessionCookies.Find(requestHeaders, ChunkName(name, chunk)) is not { } part)
            {
                return (null, null, "missing session cookie chunk");
            }

            buffer.Append(part);
        }

        return (buffer.ToString(), initial, null);
    }

    public static string ChunkName(string name, int chunk) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{name}{chunk}");

    private static byte[]? Decode(string encoded)
    {
        var buffer = new byte[Base64Url.GetMaxDecodedLength(encoded.Length)];
        return Base64Url.TryDecodeFromChars(encoded, buffer, out var written) ? buffer[..written] : null;
    }
}
