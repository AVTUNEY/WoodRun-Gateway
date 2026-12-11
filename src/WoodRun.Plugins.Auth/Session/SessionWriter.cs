using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionWriter
{
    public static (SessionSave? Save, string? Error) Prepare(SessionState session, StringValues cookies, bool remember)
    {
        var settings = session.Settings;
        var meta = session.MetaFor(remember);
        var now = session.Now;
        var creationTime = meta?.CreationTime ?? now;
        if (now - creationTime > SessionLayout.MaxRollingOffset)
        {
            return (null, "session maximum rolling offset exceeded");
        }

        var (plaintext, deflated) = Plaintext(session);
        var dataSize = SessionLayout.Base64Size(plaintext.Length);
        if (Chunks(settings, settings.CookieNameFor(remember).Length, dataSize) is not { } chunks)
        {
            return (null, settings.UsesStorage ? "session maximum data size exceeded" : "cookie size limit exceeded");
        }

        var flags = Flags(settings, meta, deflated);
        var sid = RandomNumberGenerator.GetBytes(SessionLayout.SidSize);
        var (header, ciphertext) = Seal(settings.Keys, sid, flags, creationTime, now - creationTime, dataSize, plaintext, remember);
        var sealedMeta = new SessionMeta
        {
            Timestamp = now,
            Flags = flags,
            Sid = sid,
            CreationTime = creationTime,
            RollingOffset = now - creationTime,
            DataSize = dataSize,
            IdlingOffset = 0,
            Header = header,
        };
        return (Assemble(session, cookies, remember, sealedMeta, Base64Url.EncodeToString(ciphertext), chunks), null);
    }

    private static SessionSave Assemble(SessionState session, StringValues cookies, bool remember, SessionMeta meta, string payload, int chunks)
    {
        var settings = session.Settings;
        var previous = session.MetaFor(remember);
        var builder = new SessionCookieBuilder(settings, settings.CookieNameFor(remember), remember, meta.CreationTime);
        var (merged, initialChunk) = builder.Build(cookies, Base64Url.EncodeToString(meta.Header), payload, chunks);
        if (settings.UsesStorage)
        {
            var write = StorageWrite(session, meta.Sid, payload, previous, meta.Timestamp, remember);
            return new SessionSave(merged, meta with { Ciphertext = payload }, write, remember);
        }

        merged = builder.ExpireExtraChunks(merged, previous?.DataSize, chunks);
        return new SessionSave(merged, meta with { InitialChunk = initialChunk }, null, remember);
    }

    private static int? Chunks(SessionSettings settings, int nameSize, int dataSize) =>
        settings.UsesStorage ? (dataSize > SessionLayout.MaxDataSize ? null : 1) : SessionLayout.CookieChunks(nameSize, dataSize);

    private static int Flags(SessionSettings settings, SessionMeta? meta, bool deflated) =>
        (settings.UsesStorage ? SessionLayout.FlagStorage : 0)
        | (meta?.HasFlag(SessionLayout.FlagForget) == true ? SessionLayout.FlagForget : 0)
        | (deflated ? SessionLayout.FlagDeflate : 0);

    public static void Commit(SessionState session, Microsoft.AspNetCore.Http.IHeaderDictionary responseHeaders, SessionSave save, SessionStatus? status)
    {
        responseHeaders.SetCookie = save.Cookies;
        if (save.Remember)
        {
            session.RememberMeta = save.Meta;
            return;
        }

        session.Status = status ?? SessionStatus.Open;
        session.Meta = save.Meta;
    }

    private static (byte[] Plaintext, bool Deflated) Plaintext(SessionState session)
    {
        var plaintext = Encoding.UTF8.GetBytes(session.Data.Encode());
        if (plaintext.Length <= SessionSettings.CompressionThreshold)
        {
            return (plaintext, false);
        }

        var deflated = SessionCompression.Deflate(plaintext);
        return deflated.Length < plaintext.Length ? (deflated, true) : (plaintext, false);
    }

    private static (byte[] Header, byte[] Ciphertext) Seal(SessionKeys keys, byte[] sid, int flags, long creationTime, long rollingOffset, int dataSize, byte[] plaintext, bool remember)
    {
        var header = new byte[SessionLayout.HeaderSize];
        header[0] = SessionLayout.CookieType;
        SessionLayout.Write(header, SessionLayout.FlagsOffset, SessionLayout.FlagsSize, flags);
        sid.CopyTo(header, SessionLayout.SidOffset);
        SessionLayout.Write(header, SessionLayout.CreationTimeOffset, SessionLayout.CreationTimeSize, creationTime);
        SessionLayout.Write(header, SessionLayout.RollingOffsetOffset, SessionLayout.RollingOffsetSize, rollingOffset);
        SessionLayout.Write(header, SessionLayout.DataSizeOffset, SessionLayout.DataSizeSize, dataSize);
        var ciphertext = new byte[plaintext.Length];
        var tag = header.AsSpan(SessionLayout.TagOffset, SessionLayout.TagSize);
        keys.Encrypt(sid, remember, plaintext, header.AsSpan(0, SessionLayout.TagOffset), ciphertext, tag);
        keys.Mac(sid, header.AsSpan(0, SessionLayout.MacOffset), header.AsSpan(SessionLayout.MacOffset, SessionLayout.MacSize));
        return (header, ciphertext);
    }

    private static SessionStorageWrite StorageWrite(SessionState session, byte[] sid, string payload, SessionMeta? meta, long now, bool remember)
    {
        var settings = session.Settings;
        var ttl = remember ? settings.RememberRollingTimeout : settings.RollingTimeout;
        ttl = ttl is 0 or > SessionLayout.MaxTtl ? SessionLayout.MaxTtl : ttl;
        var oldKey = meta is null ? null : Base64Url.EncodeToString(meta.Sid);
        var value = string.Concat("[\"", payload, "\"]");
        return new SessionStorageWrite(Base64Url.EncodeToString(sid), value, ttl, now, oldKey, settings.StaleTtl, SessionMetadataEntries.For(session), remember);
    }
}
