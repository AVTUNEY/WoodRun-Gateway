using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionMetadataEntries
{
    private const int HashedSubjectSize = 16;

    public static IReadOnlyList<(string Audience, string Subject)>? For(SessionState session)
    {
        if (!session.Settings.StoreMetadata)
        {
            return null;
        }

        var entries = new List<(string Audience, string Subject)>();
        var hashed = session.Data.Count == 1;
        foreach (var (audience, subject) in session.Data.Audiences())
        {
            if (audience is not null && subject is not null)
            {
                entries.Add((Encode(audience), hashed ? Subject(session.Settings, subject) : subject));
            }
        }

        return entries.Count == 0 ? null : entries;
    }

    public static string Subject(SessionSettings settings, string subject) =>
        settings.HashSubject ? Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(subject)).AsSpan(0, HashedSubjectSize)) : Encode(subject);

    private static string Encode(string value) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(value));
}
